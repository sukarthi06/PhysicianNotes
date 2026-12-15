using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

namespace PhysicianNotes.Api.Security;

public static class KeyVaultExtensions
{
    public static IHostApplicationBuilder AddGatewayKeyVault(this IHostApplicationBuilder builder)
    {
        var vaultUri = builder.Configuration["KeyVault:Uri"]
            ?? throw new InvalidOperationException("KeyVault:Uri is not configured.");

        builder.Configuration.AddAzureKeyVault(
            new Uri(vaultUri),
            new DefaultAzureCredential(),
            new AzureKeyVaultConfigurationOptions
            {
                Manager = new PrefixKeyVaultSecretManager("GatewayAuth--", "GrpcAuth--", "ServiceAuth--"),
                ReloadInterval = TimeSpan.FromMinutes(5)   // picks up secret rotation without restart
            });

        builder.Services.AddOptions<GatewayAuthOptions>()
            .Bind(builder.Configuration.GetSection(GatewayAuthOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Secret), "GatewayAuth:Secret is missing.")
            .ValidateOnStart();

        builder.Services.AddOptions<ServiceAuthOptions>()
            .Bind(builder.Configuration.GetSection(ServiceAuthOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Secret), "ServiceAuth:Secret is missing.")
            .ValidateOnStart();

        return builder;
    }

    // Load only these secrets, not everything in the vault
    private sealed class PrefixKeyVaultSecretManager(params string[] prefixes) : KeyVaultSecretManager
    {
        public override bool Load(SecretProperties secret) =>
            prefixes.Any(p => secret.Name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }
}