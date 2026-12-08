using System.ComponentModel.DataAnnotations;
using EventSalesDashboard.Application.Features.Auth.Dtos;
using EventSalesDashboard.Application.Helpers;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence;
using EventSalesDashboard.Infrastructure.Persistence.Entities;
using EventSalesDashboard.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventSalesDashboard.Application.Features.Auth;

public static class StartSignupEndpoint
{
  public record Request(string Email, string ClientConfirmUrl);
  public record Response(string Message);

  public static async Task<IResult> HandleAsync(
      [FromBody] Request request,
      UserManager<User> userManager,
      EventSalesDashboardContext dbContext,
      IEmailSender emailSender,
      CancellationToken cancellationToken)
  {
    var email = request.Email?.Trim() ?? string.Empty;

    if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
    {
      return ProblemExtension.ValidationProblem(
          "Signup validation failed",
          ["A valid email is required."]);
    }

    if (!TryValidateSignupUrl(request.ClientConfirmUrl, out var clientConfirmUri))
    {
      return ProblemExtension.ValidationProblem(
          "Signup validation failed",
          ["A valid clientConfirmUrl is required."]);
    }

    var existingUser = await userManager.FindByEmailAsync(email);

    if (existingUser is not null)
    {
      return ProblemExtension.Conflict(
          "User already exists",
          "A user with the provided email already exists.");
    }

    var previousTokens = await dbContext.SignupTokens
        .Where(t => t.Email == email && t.ConsumedAt == null)
        .ToListAsync(cancellationToken);

    foreach (var previousToken in previousTokens)
      previousToken.Consume();

    var creationResult = SignupToken.Create(email, out var rawToken);

    if (creationResult.IsFailed)
    {
      return ProblemExtension.InternalServerError(
          "Signup token generation failed",
          "Please try again later.");
    }

    var createdSignupToken = new CreatedSignupToken(creationResult.Value, rawToken);

    await dbContext.SignupTokens.AddAsync(createdSignupToken.Token, cancellationToken);
    await dbContext.SaveChangesAsync(cancellationToken);

    try
    {
      await EmailConfirmationSender.SendSignupAsync(
          email,
          clientConfirmUri,
          createdSignupToken.RawToken,
          emailSender,
          cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch
    {
      dbContext.SignupTokens.Remove(createdSignupToken.Token);
      await dbContext.SaveChangesAsync(cancellationToken);

      return ProblemExtension.InternalServerError(
          "Signup email delivery failed",
          "Please try again later.");
    }

    return Results.Ok(new Response(
        "If this email can be registered, a signup link has been sent."));
  }

  private static bool TryValidateSignupUrl(string clientConfirmUrl, out Uri clientConfirmUri)
  {
    if (!Uri.TryCreate(clientConfirmUrl, UriKind.Absolute, out var uri) ||
        (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
    {
      clientConfirmUri = null!;
      return false;
    }

    clientConfirmUri = uri;
    return true;
  }
}
