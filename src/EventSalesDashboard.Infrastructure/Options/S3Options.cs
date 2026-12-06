using System.ComponentModel.DataAnnotations;

namespace EventSalesDashboard.Infrastructure.Options;

public sealed class S3Options
{
  public const string SectionName = "S3";
  [Required]
  public string Bucket { get; init; } = string.Empty;
  [Required]
  public string Endpoint { get; init; } = string.Empty;
  [Required]
  public string Region { get; init; } = string.Empty;
  [Required]
  public string AccessKey { get; init; } = string.Empty;
  [Required]
  public string SecretAccessKey { get; init; } = string.Empty;

}
