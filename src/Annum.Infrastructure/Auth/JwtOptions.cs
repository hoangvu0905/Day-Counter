namespace Annum.Infrastructure.Auth;

/// <summary>JWT signing/validation configuration, bound from the "Jwt" configuration section.</summary>
public sealed class JwtOptions
{
    public string Issuer { get; set; } = "annum";
    public string Audience { get; set; } = "annum";

    /// <summary>Symmetric signing key (≥ 32 bytes for HMAC-SHA256). Supplied via config/user-secrets/env.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 60;
}
