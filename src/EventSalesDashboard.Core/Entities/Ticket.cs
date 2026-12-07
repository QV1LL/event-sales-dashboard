using System.Security.Cryptography;
using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Ticket : BaseEntity
{
  private const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZ";

  public string Title { get; private set; }
  public decimal Price { get; private set; }
  public string TicketCode { get; private set; }

  public Guid TargetEventId { get; private set; }
  public Event TargetEvent { get; private set; }

  public int Stock { get; private set; }

  private Ticket() { }

  private Ticket(
      string title,
      decimal price,
      string ticketCode,
      Event targetEvent,
      int stock)
  {
    Title = title;
    Price = price;
    TicketCode = ticketCode;
    TargetEvent = targetEvent;
    TargetEventId = targetEvent.Id;
    Stock = stock;
  }

  public static Result<Ticket> Create(
        string title,
        decimal price,
        Event targetEvent,
        int stock)
  {
    var errors = Validate(title, price, stock);

    if (errors.Count > 0)
      return Result.Fail(errors);

    var ticket = new Ticket(
        title,
        price,
        Generate(),
        targetEvent,
        stock);

    return Result.Ok(ticket);
  }

  public Result Update(string? title, decimal? price, int? stock)
  {
    var errors = Validate(title ?? Title, price ?? Price, stock ?? Stock);

    if (errors.Count > 0)
      return Result.Fail(errors);

    if (price is not null) Price = price.Value;
    if (stock is not null) Stock = stock.Value;

    return Result.Ok();
  }

  public Result Reserve(int quantity)
  {
    if (quantity <= 0)
      return Result.Fail("Quantity must be greater than zero");

    if (Stock < quantity)
      return Result.Fail($"Not enough stock for ticket {TicketCode}");

    Stock -= quantity;

    return Result.Ok();
  }

  public void Release(int quantity)
  {
    if (quantity > 0)
      Stock += quantity;
  }

  private static List<string> Validate(string title, decimal price, int stock)
  {
    var errors = new List<string>();

    if (string.IsNullOrWhiteSpace(title))
      errors.Add("Title cannot be empty");

    if (price < 0)
      errors.Add("Price cannot be negative");

    if (stock < 0)
      errors.Add("Stock cannot be negative");

    return errors;
  }

  public static string Generate(int length = 6)
  {
    return RandomNumberGenerator.GetString(Alphabet, length);
  }
}
