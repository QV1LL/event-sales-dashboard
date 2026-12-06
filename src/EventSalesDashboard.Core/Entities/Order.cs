using EventSalesDashboard.Core.Enums;
using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Order : BaseEntity
{
  public Guid CustomerId { get; private set; }
  public User Customer { get; private set; }

  public DateTimeOffset? PurchasedAt { get; private set; }
  public OrderStatus Status { get; private set; } = OrderStatus.Reserved;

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
    var itemResult = OrderItem.Create(this, ticket, quantity);

    if (itemResult.IsFailed)
      return itemResult.ToResult();

    _items.Add(itemResult.Value);

    return Result.Ok();
  }
}
