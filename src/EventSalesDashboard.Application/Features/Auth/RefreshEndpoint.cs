using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Services.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Auth;

public static class RefreshEndpoint
{
  public record Response(string AccessToken);

  public static async Task<IResult> HandleAsync(
        ITokenService tokenService,
        UserManager<User> userManager,
        EventSalesDashboardContext dbContext,
        HttpContext httpContext,
        CancellationToken cancellationToken)
  {
    var token = httpContext.GetRefreshTokenCookie();

    var storedToken = await dbContext.RefreshTokens
        .FirstOrDefaultAsync(rt => rt.Token == token, cancellationToken);

    if (storedToken is null)
      return ProblemExtension.Unauthorized("Invalid credentials");

    if (!storedToken.IsActive)
    {
      var activeUserTokens = await dbContext.RefreshTokens
          .Where(rt => rt.UserId == storedToken.UserId &&
                rt.RevokedAt == null && rt.ExpiresAt > DateTimeOffset.UtcNow)
          .ToListAsync(cancellationToken);

      foreach (var activeToken in activeUserTokens)
        activeToken.Revoke();

      await dbContext.SaveChangesAsync(cancellationToken);
      httpContext.DeleteRefreshTokenCookie();

      return ProblemExtension.Unauthorized("Refresh token is no longer active");
    }

    var user = await userManager.FindByIdAsync(storedToken.UserId.ToString());

    if (user is null)
      return ProblemExtension.Unauthorized("Invalid user credentials");

    var revokeResult = storedToken.Revoke();

    if (revokeResult.IsFailed)
      return ProblemExtension.Conflict(
          title: "Token revocation failed",
          errors: revokeResult.Errors.Select(e => e.Message));

    var tokensResult = tokenService.GenerateTokensPair(user);

    if (tokensResult.IsFailed)
      return ProblemExtension.InternalServerError(
          title: "Token generation failed",
          detail: string.Join(" ", tokensResult.Errors.Select(e => e.Message)));

    var (refreshToken, accessToken) = tokensResult.Value;

    await dbContext.RefreshTokens.AddAsync(refreshToken, cancellationToken);
    await dbContext.SaveChangesAsync(cancellationToken);

    httpContext.SetRefreshTokenCookie(refreshToken);

    return Results.Ok(new Response(accessToken));
  }
}
