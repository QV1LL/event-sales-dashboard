using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Event : BaseEntity
{
  public string Name { get; private set; } = string.Empty;
  public string Location { get; private set; } = string.Empty;
  public DateTimeOffset BeginAt { get; private set; }

  private Event() { }

  private Event(
      string name,
      string location,
      DateTimeOffset beginAt)
  {
    Name = name;
    Location = location;
    BeginAt = beginAt;
  }

  public static Result<Event> Create(
      string name,
      string location,
      DateTimeOffset beginAt)
  {
    var eventEntity = new Event(
        name,
        location,
        beginAt);

    return Result.Ok(eventEntity);
  }
}
