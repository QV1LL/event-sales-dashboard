using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Services.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EventSalesDashboard.Application.Features.Auth;

public static class LoginEndpoint
{
  public record Request(string Email, string Password);
  public record Response(string AccessToken);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      ITokenService tokenService,
      UserManager<User> userManager,
      SignInManager<User> signInManager,
      EventSalesDashboardContext dbContext,
      HttpContext httpContext,
      CancellationToken cancellationToken
      )
  {
    var user = await userManager.FindByEmailAsync(request.Email);

    if (user is null)
      return ProblemExtension.NotFound(
          "User not found",
          $"User with email {request.Email} does not exist");

    var signInResult = await signInManager.CheckPasswordSignInAsync(
      user,
      request.Password,
      lockoutOnFailure: true);

    if (!signInResult.Succeeded)
      return ProblemExtension.Unauthorized("Invalid credentials");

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
