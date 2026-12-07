namespace EventManagement.Infrastructure.Identity;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "EventManagement";
    public string Audience { get; set; } = "EventManagementClients";
    /// <summary>Signing key (>= 32 characters). NEVER commit a real key - use Key Vault / environment variables.</summary>
    public string Key { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}
