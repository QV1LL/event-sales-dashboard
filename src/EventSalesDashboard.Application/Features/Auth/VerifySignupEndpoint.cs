using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Auth;

public static class VerifySignupEndpoint
{
  public record Request(string Token);
  public record Response(string Email, string Message);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      EventSalesDashboardContext dbContext,
      CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(request.Token))
    {
      return ProblemExtension.BadRequest(
          "Invalid signup link",
          "Invalid or expired signup link.");
    }

    var tokenHash = SignupToken.HashToken(request.Token);
    var signupToken = await dbContext.SignupTokens
        .AsNoTracking()
        .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    if (signupToken is null || !signupToken.IsActive)
    {
      return ProblemExtension.BadRequest(
          "Invalid signup link",
          "Invalid or expired signup link.");
    }

    return Results.Ok(new Response(
        signupToken.Email,
        "Signup link is valid."));
  }
}
