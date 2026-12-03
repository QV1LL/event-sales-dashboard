namespace EventSalesDashboard.Core.Entities;

public class Ticket : BaseEntity
{
  public string TicketCode { get; set; }
  public Guid TargetEventId { get; set; }
  public Event TargetEvent { get; set; }
  public Guid OrderId { get; set; }
  public Order Order { get; set; }
  public Guid OwnerId { get; set; }
  public User Owner { get; set; }

  private Ticket() { }
}
