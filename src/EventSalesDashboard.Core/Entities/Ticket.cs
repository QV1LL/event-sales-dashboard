using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Ticket : BaseEntity
{
  public decimal Price { get; private set; }
  public string TicketCode { get; private set; }

  public Guid TargetEventId { get; private set; }
  public Event TargetEvent { get; private set; }

  public int Stock { get; private set; }

  private Ticket() { }

  private Ticket(
      decimal price,
      string ticketCode,
      Event targetEvent,
      int stock)
  {
    Price = price;
    TicketCode = ticketCode;
    TargetEvent = targetEvent;
    TargetEventId = targetEvent.Id;
    Stock = stock;
  }

  public static Result<Ticket> Create(
        decimal price,
        string ticketCode,
        Event targetEvent,
        int stock)
  {
    var ticket = new Ticket(
        price,
        ticketCode,
        targetEvent,
        stock);

    return Result.Ok(ticket);
  }
}
