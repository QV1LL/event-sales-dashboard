using System.Security.Cryptography;
using System.Text;
using EventSalesDashboard.Core.Entities;
using FluentResults;

namespace EventSalesDashboard.Infrastructure.Persistence.Entities;

public class SignupToken : BaseEntity
{
  private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

  public string Email { get; private set; } = string.Empty;
  public string TokenHash { get; private set; } = string.Empty;
  public DateTimeOffset ExpiresAt { get; private set; }
  public DateTimeOffset? ConsumedAt { get; private set; }

  public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
  public bool IsConsumed => ConsumedAt is not null;
  public bool IsActive => !IsConsumed && !IsExpired;

  private SignupToken()
  {
  }

  private SignupToken(string email, string tokenHash, DateTimeOffset expiresAt)
  {
    Id = Guid.NewGuid();
    Email = email;
    TokenHash = tokenHash;
    ExpiresAt = expiresAt;
  }

  public static Result<SignupToken> Create(string email, out string rawToken)
  {
    rawToken = string.Empty;

    if (string.IsNullOrWhiteSpace(email))
      return Result.Fail<SignupToken>("Email cannot be empty.");

    rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    var token = new SignupToken(
        email,
        HashToken(rawToken),
        DateTimeOffset.UtcNow.Add(Lifetime));

    return Result.Ok(token);
  }

  public static string HashToken(string rawToken)
  {
    return Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
  }

  public Result Consume()
  {
    if (IsConsumed)
      return Result.Fail("Signup token is already used.");

    if (IsExpired)
      return Result.Fail("Signup token is expired.");

    ConsumedAt = DateTimeOffset.UtcNow;

    return Result.Ok();
  }
}
