using EventSalesDashboard.Core.Enums;
using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Order : BaseEntity
{
  public Guid CustomerId { get; private set; }
  public User Customer { get; private set; }

  public DateTimeOffset? PurchasedAt { get; private set; }
  public OrderStatus Status { get; private set; } = OrderStatus.Pending;

  public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

  private readonly List<OrderItem> _items = [];

  private Order() { }

  private Order(
      User customer,
      DateTimeOffset? purchasedAt)
  {
    Customer = customer;
    CustomerId = customer.Id;
    PurchasedAt = purchasedAt;
  }

  public static Result<Order> Create(
      User customer,
      DateTimeOffset? purchasedAt = null)
  {
    var order = new Order(
        customer,
        purchasedAt);

    return Result.Ok(order);
  }

  public Result AddItem(Ticket ticket, int quantity)
  {
    if (Status != OrderStatus.Pending)
      return Result.Fail("Items can only be added to pending orders");

    var itemResult = OrderItem.Create(this, ticket, quantity);

    if (itemResult.IsFailed)
      return itemResult.ToResult();

    var reserveResult = ticket.Reserve(quantity);

    if (reserveResult.IsFailed)
      return reserveResult;

    _items.Add(itemResult.Value);

    return Result.Ok();
  }

  public Result Pay()
  {
    if (Status != OrderStatus.Pending)
      return Result.Fail("Only pending orders can be paid");

    Status = OrderStatus.Paid;
    PurchasedAt = DateTimeOffset.UtcNow;

    return Result.Ok();
  }

  public Result Cancel()
  {
    if (Status != OrderStatus.Pending)
      return Result.Fail("Only pending orders can be cancelled");

    Status = OrderStatus.Cancelled;
    ReleaseStock();

    return Result.Ok();
  }

  public Result Refund()
  {
    if (Status != OrderStatus.Paid)
      return Result.Fail("Only paid orders can be refunded");

    Status = OrderStatus.Refunded;
    ReleaseStock();

    return Result.Ok();
  }

  private void ReleaseStock()
  {
    foreach (var item in _items)
      item.Ticket?.Release(item.Quantity);
  }
}
