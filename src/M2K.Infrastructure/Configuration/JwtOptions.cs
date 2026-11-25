namespace M2K.Infrastructure.Configuration;

/// <summary>
/// Bound from the "Jwt" configuration section. Secrets should come from
/// user-secrets/environment variables, never from committed appsettings.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}
