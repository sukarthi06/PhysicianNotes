using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace PhysicianNotes.Api.Security;

public sealed class GatewaySecretMiddleware(
    RequestDelegate next,
    IOptionsMonitor<GatewayAuthOptions> options,
    ILogger<GatewaySecretMiddleware> logger)
{
    private const string HeaderName = "X-Gateway-Secret";

    // Health probes, plus API docs (mapped only in Development and Local)
    private static readonly PathString[] ExemptPrefixes =
        ["/health", "/alive", "/openapi", "/scalar", "/swagger"];

    // PhysicianWorker calls this directly, without the gateway
    private static readonly PathString WorkerPath = "/api/physiciannoteservice/physician-note";

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;

        // "/" must be an exact match: StartsWithSegments("/") would match every path
        var isRoot = !path.HasValue || path.Value == "/";

        var isWorkerCall = HttpMethods.IsPost(context.Request.Method)
            && path.Equals(WorkerPath, StringComparison.OrdinalIgnoreCase);

        if (isRoot || isWorkerCall || ExemptPrefixes.Any(p => path.StartsWithSegments(p)))
        {
            await next(context);
            return;
        }

        var provided = context.Request.Headers[HeaderName].ToString();
        var gatewayAuth = options.CurrentValue;

        if (!IsMatch(provided, gatewayAuth.Secret) && !IsMatch(provided, gatewayAuth.NextSecret))
        {
            logger.LogWarning("Rejected request: missing or invalid gateway secret.");
            await Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized")
                .ExecuteAsync(context);
            return;
        }

        await next(context);
    }

    // Hash first so the comparison is fixed-length and constant-time
    private static bool IsMatch(string provided, string expected)
    {
        if (string.IsNullOrEmpty(provided) || string.IsNullOrEmpty(expected))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
    }
}