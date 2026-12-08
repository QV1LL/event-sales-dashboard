using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Persistence.Entities;
using EventSalesDashboard.Infrastructure.Services.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Auth;

public static class CompleteSignupEndpoint
{
  public record Request(string Token, string Username, string Password);
  public record Response(string AccessToken, string Message);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      UserManager<User> userManager,
      ITokenService tokenService,
      EventSalesDashboardContext dbContext,
      HttpContext httpContext,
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
        .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    if (signupToken is null || !signupToken.IsActive)
    {
      return ProblemExtension.BadRequest(
          "Invalid signup link",
          "Invalid or expired signup link.");
    }

    await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

    var userResult = User.Create(request.Username, signupToken.Email);

    if (userResult.IsFailed)
    {
      return ProblemExtension.ValidationProblem(
          "User validation failed",
          userResult.Errors);
    }

    var user = userResult.Value;
    user.EmailConfirmed = true;

    var creatingResult = await userManager.CreateAsync(user, request.Password);

    if (!creatingResult.Succeeded)
    {
      return ProblemExtension.FromIdentityResult(
          creatingResult,
          "User registration failed");
    }

    var tokensResult = tokenService.GenerateTokensPair(user);

    if (tokensResult.IsFailed)
    {
      return ProblemExtension.InternalServerError(
          "Token generation failed",
          string.Join(" ", tokensResult.Errors.Select(e => e.Message)));
    }

    var (refreshToken, accessToken) = tokensResult.Value;

    var otherActiveTokens = await dbContext.SignupTokens
        .Where(t => t.Email == signupToken.Email &&
                    t.Id != signupToken.Id &&
                    t.ConsumedAt == null)
        .ToListAsync(cancellationToken);

    foreach (var otherToken in otherActiveTokens)
      otherToken.Consume();

    var consumeResult = signupToken.Consume();

    if (consumeResult.IsFailed)
    {
      return ProblemExtension.BadRequest(
          "Invalid signup link",
          "Invalid or expired signup link.");
    }

    await dbContext.RefreshTokens.AddAsync(refreshToken, cancellationToken);
    await dbContext.SaveChangesAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);

    httpContext.SetRefreshTokenCookie(refreshToken);

    return Results.Ok(new Response(
        accessToken,
        "Account created successfully."));
  }
}
