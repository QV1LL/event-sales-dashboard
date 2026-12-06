using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Event : BaseEntity
{
  public string Title { get; private set; } = string.Empty;
  public string Description { get; private set; } = string.Empty;
  public string Category { get; private set; } = string.Empty;
  public string Location { get; private set; } = string.Empty;

  public DateTimeOffset BeginAt { get; private set; }
  public bool IsActive => BeginAt > DateTimeOffset.UtcNow;

  public Guid OwnerId { get; set; }
  public User Owner { get; set; }

  public List<string> Organizers { get; private set; } = [];
  public List<Ticket> Tickets { get; private set; } = [];

  private Event() { }

  private Event(
      string title,
      string description,
      string location,
      string category,
      DateTimeOffset beginAt,
      User owner)
  {
    Title = title;
    Description = description;
    Location = location;
    Category = category;
    BeginAt = beginAt;
    Owner = owner;
    OwnerId = owner.Id;
  }

  public static Result<Event> Create(
      string title,
      string description,
      string location,
      string category,
      DateTimeOffset beginAt,
      User owner)
  {
    if (string.IsNullOrWhiteSpace(title))
      return Result.Fail("Title cannot be empty");

    if (string.IsNullOrWhiteSpace(description))
      return Result.Fail("Description cannot be empty");

    if (string.IsNullOrWhiteSpace(category))
      return Result.Fail("Category cannot be empty");

    if (beginAt < DateTimeOffset.UtcNow)
      return Result.Fail("Event begin date must be in the future");

    var eventEntity = new Event(
        title,
        description,
        location,
        category,
        beginAt,
        owner);

    return Result.Ok(eventEntity);
  }
}
