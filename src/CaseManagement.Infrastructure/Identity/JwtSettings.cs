namespace CaseManagement.Infrastructure.Identity;

public class JwtSettings
{
    //Name of the section in appsettings / environment variables (JwtSettings__Key).
    public const string SectionName = "JwtSettings";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    //Access tokens are short-lived;refresh tokens live much longer.
    public int ExpiryMinutes { get; set; }
    public int RefreshTokenDays { get; set; }
}
