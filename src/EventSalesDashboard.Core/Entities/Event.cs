namespace EventSalesDashboard.Core.Entities;

public class Event : BaseEntity
{
  public string Name { get; set; }
  public string Location { get; set; }
  public DateTimeOffset BeginAt { get; set; }
}
