using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EventSalesDashboard.Application.Features.Auth;

public static class ResendConfirmationEmailEndpoint
{
  public record Request(string Email, string ClientConfirmUrl);
  public record Response(string Message);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      UserManager<User> userManager,
      IEmailSender emailSender,
      CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(request.Email) ||
        string.IsNullOrWhiteSpace(request.ClientConfirmUrl))
    {
      return ProblemExtension.ValidationProblem(
          "Confirmation email validation failed",
          ["Email and clientConfirmUrl are required."]);
    }

    var user = await userManager.FindByEmailAsync(request.Email);

    if (user is not null && !user.EmailConfirmed)
    {
      await EmailConfirmationSender.SendAsync(
          user,
          request.ClientConfirmUrl,
          userManager,
          emailSender,
          cancellationToken);
    }

    return Results.Ok(new Response(
        "If an unconfirmed account exists for this email, a confirmation link has been sent."));
  }
}
