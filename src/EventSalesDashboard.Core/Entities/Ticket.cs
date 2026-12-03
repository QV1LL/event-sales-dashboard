using FluentResults;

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

  public int Stock { get; set; }

  private Ticket() { }

  private Ticket(
      string ticketCode,
      Event targetEvent,
      Order order,
      User owner,
      int stock)
  {
    TicketCode = ticketCode;
    TargetEvent = targetEvent;
    TargetEventId = targetEvent.Id;
    Order = order;
    OrderId = order.Id;
    Owner = owner;
    OwnerId = owner.Id;
    Stock = stock;
  }

  public static Result<Ticket> Create(
        string ticketCode,
        Event targetEvent,
        Order order,
        User owner,
        int stock)
  {
    var ticket = new Ticket(
        ticketCode,
        targetEvent,
        order,
        owner,
        stock);

    return Result.Ok(ticket);
  }
}
