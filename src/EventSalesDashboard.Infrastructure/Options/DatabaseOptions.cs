using System.ComponentModel.DataAnnotations;

namespace EventSalesDashboard.Infrastructure.Options;

public class DatabaseOptions
{
  public const string SectionName = "Database";

  [Required]
  public string ConnectionString { get; init; } = string.Empty;
}
