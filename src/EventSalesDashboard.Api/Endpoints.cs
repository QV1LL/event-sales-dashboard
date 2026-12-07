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

    authGroup.MapPost("/register", RegisterEndpoint.HandleAsync)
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
      .RequireAuthorization();

    eventsGroup.MapGet("/", GetAllEventsEndpoint.HandleAsync)
      .AllowAnonymous();
    eventsGroup.MapGet("/active", GetActiveEventsEndpoint.HandleAsync)
      .AllowAnonymous();
    eventsGroup.MapGet("/my", GetUserEventsEndpoint.HandleAsync);
    eventsGroup.MapGet("/{id:guid}", GetEventByIdEndpoint.HandleAsync)
      .AllowAnonymous();
    eventsGroup.MapPost("/", AddEventEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    eventsGroup.MapPatch("/{eventId:guid}/organizers", SetEventOrganizersEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    eventsGroup.MapPut("/{eventId:guid}/image", UploadEventImageEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail)
      .DisableAntiforgery();
    eventsGroup.MapDelete("/{eventId:guid}/image", DeleteEventImageEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    eventsGroup.MapDelete("/{eventId:guid}", DeleteEventEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    eventsGroup.MapPatch("/{eventId:guid}", UpdateEventEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    eventsGroup.MapGet("/{eventId:guid}/tickets", GetTicketsByEvent.HandleAsync)
      .AllowAnonymous();

    var ticketsGroup = app.MapGroup("/api/tickets")
      .WithTags("Tickets")
      .RequireAuthorization();

    ticketsGroup.MapPost("/", AddTicketEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    ticketsGroup.MapGet("/{ticketId:guid}", GetTicketByIdEndpoint.HandleAsync)
      .AllowAnonymous();
    ticketsGroup.MapGet("/event/{eventId:guid}", GetTicketsByEvent.HandleAsync);
    ticketsGroup.MapPatch("/{ticketId:guid}", UpdateTicketEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    ticketsGroup.MapDelete("/{ticketId:guid}", DeleteTicketEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);

    var ordersGroup = app.MapGroup("/api/orders")
      .WithTags("Orders")
      .RequireAuthorization();

    ordersGroup.MapGet("/my", GetUserOrdersEndpoint.HandleAsync);
    ordersGroup.MapGet("/{orderId:guid}", GetOrderDetailsEndpoint.HandleAsync);
    ordersGroup.MapPost("/", AddOrderEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    ordersGroup.MapPost("/{orderId:guid}/pay", PayOrderEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    ordersGroup.MapPost("/{orderId:guid}/cancel", CancelOrderEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
    ordersGroup.MapPost("/{orderId:guid}/refund", RefundOrderEndpoint.HandleAsync)
      .RequireAuthorization(AuthPolicies.VerifiedEmail);
  }
}
