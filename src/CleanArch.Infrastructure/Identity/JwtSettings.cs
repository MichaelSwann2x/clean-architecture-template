namespace CleanArch.Infrastructure.Identity;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "CleanArchTemplate";

    public string Audience { get; set; } = "CleanArchTemplate";

    public int ExpiryMinutes { get; set; } = 60;
}
