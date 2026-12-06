using FluentResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace EventSalesDashboard.Application.Helpers;

public static class ProblemExtension
{
  public static IResult BadRequest(string title, string? detail = null)
  {
    return Results.Problem(
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status400BadRequest);
  }

  public static IResult Unauthorized(string title = "Unauthorized", string? detail = null)
  {
    return Results.Problem(
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status401Unauthorized);
  }

  public static IResult Forbidden(string title = "Forbidden", string? detail = null)
  {
    return Results.Problem(
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status403Forbidden);
  }

  public static IResult NotFound(string title = "Resource not found", string? detail = null)
  {
    return Results.Problem(
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status404NotFound);
  }

  public static IResult Conflict(string title, string? detail = null, IEnumerable<string>? errors = null)
  {
    Dictionary<string, object?>? extensions = errors is not null
        ? new Dictionary<string, object?> { ["errors"] = errors.ToArray() }
        : null;

    return Results.Problem(
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status409Conflict,
        extensions: extensions);
  }

  public static IResult ValidationProblem(string title, IEnumerable<string> errors)
  {
    return Results.Problem(
        title: title,
        detail: "One or more validation errors occurred.",
        statusCode: StatusCodes.Status422UnprocessableEntity,
        extensions: new Dictionary<string, object?>
        {
          ["errors"] = errors.ToArray()
        });
  }

  public static IResult ValidationProblem(string title, IEnumerable<IReason> reasons)
  {
    return ValidationProblem(title, reasons.Select(r => r.Message));
  }

  public static IResult InternalServerError(string title = "Internal server error", string? detail = null)
  {
    return Results.Problem(
        title: title,
        detail: detail ?? "An unexpected error occurred while processing the request.",
        statusCode: StatusCodes.Status500InternalServerError);
  }

  public static IResult FromIdentityResult(IdentityResult result, string title = "Identity operation failed")
  {
    var errors = result.Errors.ToList();

    if (errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
    {
      return Conflict(
          title: "User already exists",
          detail: "A user with the provided email or username already exists.",
          errors: errors.Select(e => e.Description));
    }

    if (errors.Any(e => e.Code is "PasswordMismatch" or "InvalidToken"))
    {
      return Unauthorized(
          title: "Invalid credentials or token",
          detail: string.Join(" ", errors.Select(e => e.Description)));
    }

    if (errors.Any(e => e.Code is "ConcurrencyFailure"))
    {
      return Conflict(
          title: "Concurrency conflict",
          detail: "The record was modified by another request.");
    }

    return ValidationProblem(title, errors.Select(e => e.Description));
  }
}
