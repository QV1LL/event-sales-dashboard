using FluentResults;

namespace EventSalesDashboard.Core.Entities;

public class Event : BaseEntity
{
  public string Title { get; private set; } = string.Empty;
  public string Description { get; private set; } = string.Empty;
  public string Category { get; private set; } = string.Empty;
  public string Location { get; private set; } = string.Empty;

  public DateTimeOffset BeginAt { get; private set; }
  public DateTimeOffset? EndAt { get; private set; }
  public bool IsActive => BeginAt > DateTimeOffset.UtcNow;

  public Guid OwnerId { get; private set; }
  public User Owner { get; private set; }

  public Guid? ImageId { get; private set; }
  public Image? Image { get; private set; }

  public List<string> Organizers { get; private set; } = [];
  public List<Ticket> Tickets { get; private set; } = [];

  private Event() { }

  private Event(
      string title,
      string description,
      string location,
      string category,
      DateTimeOffset beginAt,
      User owner,
      DateTimeOffset? endAt)

  {
    Title = title;
    Description = description;
    Location = location;
    Category = category;
    BeginAt = beginAt;
    EndAt = endAt;
    Owner = owner;
    OwnerId = owner.Id;
  }

  public static Result<Event> Create(
      string title,
      string description,
      string location,
      string category,
      DateTimeOffset beginAt,
      User owner,
      DateTimeOffset? endAt)
  {
    if (string.IsNullOrWhiteSpace(title))
      return Result.Fail("Title cannot be empty");

    if (string.IsNullOrWhiteSpace(description))
      return Result.Fail("Description cannot be empty");

    if (string.IsNullOrWhiteSpace(category))
      return Result.Fail("Category cannot be empty");

    if (beginAt < DateTimeOffset.UtcNow)
      return Result.Fail("Event begin date must be in the future");

    if (beginAt >= endAt && endAt is not null)
      return Result.Fail("Event end date must be after begin");

    var eventEntity = new Event(
        title,
        description,
        location,
        category,
        beginAt,
        owner,
        endAt);

    return Result.Ok(eventEntity);
  }

  public Result Update(
    string? title,
    string? description,
    string? category,
    string? location,
    DateTimeOffset? beginAt,
    DateTimeOffset? endAt)
  {
    var errors = new List<string>();

    if (title is not null && string.IsNullOrWhiteSpace(title))
      errors.Add("Title cannot be empty");

    if (description is not null && string.IsNullOrWhiteSpace(description))
      errors.Add("Description cannot be empty");

    if (category is not null && string.IsNullOrWhiteSpace(category))
      errors.Add("Category cannot be empty");

    if (location is not null && string.IsNullOrWhiteSpace(location))
      errors.Add("Location cannot be empty");

    if (beginAt is not null && beginAt != BeginAt && beginAt < DateTimeOffset.UtcNow)
      errors.Add("Event begin date must be in the future");

    var newBegin = beginAt ?? BeginAt;
    var newEnd = endAt ?? EndAt;

    if (newEnd is not null && newBegin >= newEnd)
      errors.Add("Event end date must be after begin");

    if (errors.Count > 0)
      return Result.Fail(errors);

    if (title is not null) Title = title.Trim();
    if (description is not null) Description = description.Trim();
    if (category is not null) Category = category.Trim();
    if (location is not null) Location = location.Trim();

    BeginAt = newBegin;
    EndAt = newEnd;

    return Result.Ok();
  }

  public Result SetOrganizers(List<string> organizers)
  {
    if (organizers.Any(o => string.IsNullOrWhiteSpace(o)))
      return Result.Fail("Cannot add empty organizer name");

    if (organizers.Any(o => o.Contains(';')))
      return Result.Fail("Organizer name cannot contain semicolon char");

    Organizers = [.. organizers];

    return Result.Ok();
  }

  public void SetImage(Image image) => Image = image;

  public void RemoveImage()
  {
    Image = null;
    ImageId = null;
  }
}
