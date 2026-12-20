namespace OutletIQ.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "OutletIQ";
    public string Audience { get; set; } = "OutletIQ.Web";

    /// <summary>
    /// HMAC-SHA256 signing key, at least 32 characters. Comes from configuration
    /// (environment variable Jwt__Key, user secrets or a key vault), never from source control.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 480; // one shift
}
