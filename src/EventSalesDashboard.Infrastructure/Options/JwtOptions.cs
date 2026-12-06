using System.ComponentModel.DataAnnotations;

namespace EventSalesDashboard.Infrastructure.Options;

public class JwtOptions
{
  public const string SectionName = "Jwt";

  [Required, MinLength(32)]
  public string Key { get; init; } = string.Empty;

  [Required]
  public string Issuer { get; init; } = string.Empty;

  [Required]
  public string Audience { get; init; } = string.Empty;

  [Range(1, 1440)]
  public int ExpiresInMinutes { get; init; }
  [Range(1, 365)]
  public int RefreshTokenExpriresInDays { get; init; }
}
