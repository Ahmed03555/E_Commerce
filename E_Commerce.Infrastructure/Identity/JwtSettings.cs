namespace E_Commerce.Infrastructure.Identity;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    /// <summary>At least 32 characters. Put the real value in user-secrets / environment variables.</summary>
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 14;
}
