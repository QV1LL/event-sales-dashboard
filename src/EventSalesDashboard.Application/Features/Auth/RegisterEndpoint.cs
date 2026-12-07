using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Services.Auth;
using EventSalesDashboard.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EventSalesDashboard.Application.Features.Auth;

public static class RegisterEndpoint
{
  public record Request(
      string Username,
      string Email,
      string Password,
      string ClientConfirmUrl);
  public record Response(
      string AccessToken,
      string Message);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      ITokenService tokenService,
      UserManager<User> userManager,
      EventSalesDashboardContext dbContext,
      HttpContext httpContext,
      CancellationToken cancellationToken,
      IEmailSender emailSender)
  {
    var userResult = User.Create(request.Username, request.Email);

    if (userResult.IsFailed)
      return ProblemExtension.ValidationProblem("User validation failed", userResult.Errors);

    var user = userResult.Value;
    var creatingResult = await userManager.CreateAsync(user, request.Password);

    if (!creatingResult.Succeeded)
      return ProblemExtension.FromIdentityResult(creatingResult, "User registration failed");

    var tokensResult = tokenService.GenerateTokensPair(user);

    if (tokensResult.IsFailed)
      return ProblemExtension.InternalServerError(
          title: "Token generation failed",
          detail: string.Join(" ", tokensResult.Errors.Select(e => e.Message)));

    var (refreshToken, accessToken) = tokensResult.Value;

    await dbContext.RefreshTokens.AddAsync(refreshToken, cancellationToken);
    await dbContext.SaveChangesAsync(cancellationToken);

    httpContext.SetRefreshTokenCookie(refreshToken);

    await EmailConfirmationSender.SendAsync(
        user,
        request.ClientConfirmUrl,
        userManager,
        emailSender,
        cancellationToken);

    return Results.Ok(new Response(
          accessToken, $"Confirmation link was sent to {request.Email}"));
  }
}
