using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class OrderItem : BaseEntity
{
  public Guid OrderId { get; private set; }
  public Order Order { get; private set; }

  public Guid TicketId { get; private set; }
  public Ticket Ticket { get; private set; }


  public decimal PriceOnAdd { get; private set; }
  public int Quantity { get; private set; }

  private OrderItem() { }

  private OrderItem(
      Order order,
      Ticket ticket,
      int quantity)
  {
    Order = order;
    OrderId = order.Id;
    Ticket = ticket;
    TicketId = ticket.Id;
    Quantity = quantity;
    PriceOnAdd = ticket.Price;
  }

  public static Result<OrderItem> Create(
      Order order,
      Ticket ticket,
      int quantity)
  {
    if (quantity <= 0)
      return Result.Fail("Quantity must be greater than zero");

    var orderItem = new OrderItem(
        order,
        ticket,
        quantity);

    return Result.Ok(orderItem);
  }
}
