namespace PhysicianNotes.Api.Security;

public sealed class ServiceAuthOptions
{
    public const string SectionName = "ServiceAuth";

    public string Secret { get; set; } = string.Empty;
    public string NextSecret { get; set; } = string.Empty;
}