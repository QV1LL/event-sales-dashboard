using System.Text;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace EventSalesDashboard.Application.Features.Auth;

public static class ConfirmEmailEndpoint
{
  public record Request(Guid UserId, string Token);
  public record Response(string Message);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      UserManager<User> userManager)
  {
    var user = await userManager.FindByIdAsync(request.UserId.ToString());

    if (user is null)
      return ProblemExtension.BadRequest(
          "Email confirmation failed",
          "Invalid or expired confirmation link.");

    if (user.EmailConfirmed)
      return Results.Ok(new Response("Email is already confirmed."));

    if (string.IsNullOrWhiteSpace(request.Token))
      return ProblemExtension.BadRequest(
          "Email confirmation failed",
          "Invalid or expired confirmation link.");

    string rawToken;

    try
    {
      rawToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
    }
    catch (Exception exception) when (exception is FormatException or ArgumentException)
    {
      return ProblemExtension.BadRequest(
          "Email confirmation failed",
          "Invalid or expired confirmation link.");
    }

    var result = await userManager.ConfirmEmailAsync(user, rawToken);

    if (!result.Succeeded)
      return ProblemExtension.BadRequest(
          "Email confirmation failed",
          string.Join(" ", result.Errors.Select(e => e.Description)));

    return Results.Ok(new Response("Email confirmed successfully."));
  }
}
