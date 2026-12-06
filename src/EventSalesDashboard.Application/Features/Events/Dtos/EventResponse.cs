using System.Linq.Expressions;
using EventSalesDashboard.Core.Entities;

namespace EventSalesDashboard.Application.Features.Events.Dtos;

public sealed record EventResponse(
    Guid Id,
    string Title,
    string Description,
    string Category,
    string Location,
    DateTimeOffset BeginAt,
    List<string> Organizers);

public static class EventMappings
{
  public static Expression<Func<Event, EventResponse>> ToResponse =>
      e => new EventResponse(
          e.Id,
          e.Title,
          e.Description,
          e.Category,
          e.Location,
          e.BeginAt,
          e.Organizers);
}
