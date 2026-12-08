using EventSalesDashboard.Application.Features.Auth;
using EventSalesDashboard.Application.Features.Events;
using EventSalesDashboard.Application.Features.Orders;
using EventSalesDashboard.Application.Features.Tickets;
using EventSalesDashboard.Infrastructure.Services.Auth;

namespace EventSalesDashboard.Api;

public static class Endpoints
{
  public static void MapEndpoints(
      this WebApplication app)
  {
    var authGroup = app.MapGroup("/api/auth")
      .WithTags("Auth")
      .RequireAuthorization();

    authGroup.MapPost("/signup/start", StartSignupEndpoint.HandleAsync)
      .AllowAnonymous();
    authGroup.MapPost("/signup/verify", VerifySignupEndpoint.HandleAsync)
      .AllowAnonymous();
    authGroup.MapPost("/signup/complete", CompleteSignupEndpoint.HandleAsync)
      .AllowAnonymous();
    authGroup.MapPost("/login", LoginEndpoint.HandleAsync)
      .AllowAnonymous();
    authGroup.MapPost("/refresh", RefreshEndpoint.HandleAsync)
      .AllowAnonymous();
    authGroup.MapPost("/confirm-email", ConfirmEmailEndpoint.HandleAsync)
      .AllowAnonymous();
    authGroup.MapPost("/resend-confirmation-email", ResendConfirmationEmailEndpoint.HandleAsync)
      .AllowAnonymous();

    var eventsGroup = app.MapGroup("/api/events")
      .WithTags("Events")
      .RequireAuthorization(AuthPolicies.VerifiedEmail);

    eventsGroup.MapGet("/", GetAllEventsEndpoint.HandleAsync)
      .AllowAnonymous();
    eventsGroup.MapGet("/active", GetActiveEventsEndpoint.HandleAsync)
      .AllowAnonymous();
    eventsGroup.MapGet("/my", GetUserEventsEndpoint.HandleAsync);
    eventsGroup.MapGet("/{id:guid}", GetEventByIdEndpoint.HandleAsync)
      .AllowAnonymous();
    eventsGroup.MapPost("/", AddEventEndpoint.HandleAsync);
    eventsGroup.MapPatch("/{eventId:guid}/organizers", SetEventOrganizersEndpoint.HandleAsync);
    eventsGroup.MapPut("/{eventId:guid}/image", UploadEventImageEndpoint.HandleAsync)
      .DisableAntiforgery();
    eventsGroup.MapDelete("/{eventId:guid}/image", DeleteEventImageEndpoint.HandleAsync);
    eventsGroup.MapDelete("/{eventId:guid}", DeleteEventEndpoint.HandleAsync);
    eventsGroup.MapPatch("/{eventId:guid}", UpdateEventEndpoint.HandleAsync);
    eventsGroup.MapGet("/{eventId:guid}/tickets", GetTicketsByEvent.HandleAsync)
      .AllowAnonymous();

    var ticketsGroup = app.MapGroup("/api/tickets")
      .WithTags("Tickets")
      .RequireAuthorization(AuthPolicies.VerifiedEmail);

    ticketsGroup.MapPost("/", AddTicketEndpoint.HandleAsync);
    ticketsGroup.MapGet("/{ticketId:guid}", GetTicketByIdEndpoint.HandleAsync)
      .AllowAnonymous();
    ticketsGroup.MapGet("/event/{eventId:guid}", GetTicketsByEvent.HandleAsync);
    ticketsGroup.MapPatch("/{ticketId:guid}", UpdateTicketEndpoint.HandleAsync);
    ticketsGroup.MapDelete("/{ticketId:guid}", DeleteTicketEndpoint.HandleAsync);

    var ordersGroup = app.MapGroup("/api/orders")
      .WithTags("Orders")
      .RequireAuthorization(AuthPolicies.VerifiedEmail);

    ordersGroup.MapGet("/my", GetUserOrdersEndpoint.HandleAsync);
    ordersGroup.MapGet("/{orderId:guid}", GetOrderDetailsEndpoint.HandleAsync);
    ordersGroup.MapPost("/", AddOrderEndpoint.HandleAsync);
    ordersGroup.MapPost("/{orderId:guid}/pay", PayOrderEndpoint.HandleAsync);
    ordersGroup.MapPost("/{orderId:guid}/cancel", CancelOrderEndpoint.HandleAsync);
    ordersGroup.MapPost("/{orderId:guid}/refund", RefundOrderEndpoint.HandleAsync);
  }
}
