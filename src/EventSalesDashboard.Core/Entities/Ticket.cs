using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Ticket : BaseEntity
{
  public string TicketCode { get; set; }

  public Guid TargetEventId { get; set; }
  public Event TargetEvent { get; set; }

  public Guid OrderId { get; set; }
  public Order Order { get; set; }

  public int Stock { get; set; }

  private Ticket() { }

  private Ticket(
      string ticketCode,
      Event targetEvent,
      Order order,
      int stock)
  {
    TicketCode = ticketCode;
    TargetEvent = targetEvent;
    TargetEventId = targetEvent.Id;
    Order = order;
    OrderId = order.Id;
    Stock = stock;
  }

  public static Result<Ticket> Create(
        string ticketCode,
        Event targetEvent,
        Order order,
        int stock)
  {
    var ticket = new Ticket(
        ticketCode,
        targetEvent,
        order,
        stock);

    return Result.Ok(ticket);
  }
}
