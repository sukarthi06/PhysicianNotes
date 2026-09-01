using Azure.Storage.Blobs;
using ClinicalGrpcService.Grpc.Protos;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using OpenAI;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using PhysicianNotes.Application.Blob;
using PhysicianNotes.Application.Grpc;
using PhysicianNotes.Application.UseCases.GeneratePhysicianNote;
using PhysicianNotes.Infrastructure.Ai;
using PhysicianNotes.Infrastructure.Blob;
using PhysicianNotes.Infrastructure.Clinical;
using PhysicianNotes.Infrastructure.Data.Grpc;
using PhysicianNotes.Infrastructure.Data.Mappers;
using Polly;
using RecordingGrpcService.Grpc.Protos;
using Serilog;
using Serilog.Sinks.OpenTelemetry;
using System.ClientModel;

namespace PhysicianNotes.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IChatClient>(_ =>
        {
            var apiKey = configuration["OpenAI:ApiKey"]!;
            var model = configuration["OpenAI:Model"]!;

            var credential = new ApiKeyCredential(apiKey);

            var options = new OpenAIClientOptions
            {
                Endpoint = new Uri(configuration["OpenAI:Endpoint"]!)
            };

            return new OpenAIClient(credential, options)
                .GetChatClient(model)
                .AsIChatClient();
        });

        #region "Grpc"

        services.AddGrpcClient<RecordingService.RecordingServiceClient>(o =>
        {
            o.Address = new Uri(configuration["RecordingGrpcService:Address"]!);
        });
        services.AddScoped<IRecordingSessionGrpcClient, RecordingSessionGrpcClient>();

        services.AddGrpcClient<PhysiciansNoteRecording.PhysiciansNoteRecordingClient>(o =>
        {
            o.Address = new Uri(configuration["ClinicalGrpcService:Address"]!);
        });
        services.AddSingleton<PhysicianNoteRecordingMapper>();
        services.AddScoped<IPhyNoteRecordingGrpcClient, PhyNoteRecordingGrpcClient>();

        #endregion

        #region "Blob"

        services.Configure<AzureBlobStorageOptions>(
           configuration.GetSection(AzureBlobStorageOptions.SectionName));
        services.AddSingleton<BlobServiceClient>(sp =>
            new BlobServiceClient(configuration["Azure:StorageConnectionString"]));

        services.AddSingleton<ITranscriptObjectStorage, AzureBlobTranscriptStorage>();

        #endregion

        services.AddScoped<IClinicalFactsExtractor, OpenAiClinicalFactsExtractor>();
        services.AddScoped<ISoapNoteGenerator, OpenAiSoapNoteGenerator>();

        services.AddHttpClient<IIcd10CodeLookup, Icd10CodeLookup>(client =>
        {
            client.BaseAddress = new Uri(configuration["Icd10Lookup:BaseUrl"]!);
        })
        .AddResilienceHandler("icd10-retry", builder =>
        {
            builder.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromMilliseconds(500),
                ShouldHandle = args => ValueTask.FromResult(
                    args.Outcome.Result is { IsSuccessStatusCode: false } ||
                    args.Outcome.Exception is HttpRequestException)
            });
        });

        return services;
    }

    public static void AddHostInfrastructure(
    this IHostBuilder hostBuilder,
    IConfiguration configuration)
    {
        var otlpEndpoint = configuration["Otlp:Endpoint"] ?? "http://localhost:4317";
        var otlpProtocol = configuration["Otlp:Protocol"] ?? "grpc";
        var otlpHeaders = configuration["Otlp:Headers"];
        var serilogProtocol = otlpProtocol.Equals("http/protobuf", StringComparison.OrdinalIgnoreCase)
            ? OtlpProtocol.HttpProtobuf
            : OtlpProtocol.Grpc;

        hostBuilder.UseSerilog((context, services, loggerConfiguration) =>
        {
            loggerConfiguration
                .ReadFrom.Configuration(configuration)
                .ReadFrom.Services(services);

            if (context.HostingEnvironment.IsEnvironment("Local"))
                return;

            loggerConfiguration.WriteTo.OpenTelemetry(options =>
            {
                options.Endpoint = otlpEndpoint;
                options.Protocol = serilogProtocol;
                options.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = "PhysicianNotes.Api"
                };
                if (!string.IsNullOrEmpty(otlpHeaders))
                {
                    options.Headers = otlpHeaders
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(kv => kv.Split('=', 2))
                        .ToDictionary(parts => parts[0].Trim(), parts => Uri.UnescapeDataString(parts[1].Trim()));
                }
            });
        });
    }

    public static IServiceCollection AddObservability(
    this IServiceCollection services,
    IConfiguration configuration)
    {
        var otlpEndpoint = configuration["Otlp:Endpoint"] ?? "http://localhost:4317";
        var otlpProtocol = configuration["Otlp:Protocol"] ?? "grpc";
        var otlpHeaders = configuration["Otlp:Headers"];
        var exportProtocol = otlpProtocol.Equals("http/protobuf", StringComparison.OrdinalIgnoreCase)
            ? OtlpExportProtocol.HttpProtobuf
            : OtlpExportProtocol.Grpc;

        var tracesEndpoint = new Uri(configuration["Otlp:TracesEndpoint"] ?? otlpEndpoint);
        var metricsEndpoint = new Uri(configuration["Otlp:MetricsEndpoint"] ?? otlpEndpoint);

        void ConfigureTraceExporter(OtlpExporterOptions otlp)
        {
            otlp.Endpoint = tracesEndpoint;
            otlp.Protocol = exportProtocol;
            if (!string.IsNullOrEmpty(otlpHeaders))
                otlp.Headers = otlpHeaders;
        }

        void ConfigureMetricExporter(OtlpExporterOptions otlp)
        {
            otlp.Endpoint = metricsEndpoint;
            otlp.Protocol = exportProtocol;
            if (!string.IsNullOrEmpty(otlpHeaders))
                otlp.Headers = otlpHeaders;
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName: "PhysicianNotes.Api"))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = httpContext => httpContext.Request.Path != "/")
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(ConfigureTraceExporter))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddOtlpExporter(ConfigureMetricExporter));

        return services;
    }
}
