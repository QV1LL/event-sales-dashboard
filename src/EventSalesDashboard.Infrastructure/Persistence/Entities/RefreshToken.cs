using System.Security.Cryptography;
using EventSalesDashboard.Core.Entities;
using FluentResults;

namespace EventSalesDashboard.Infrastructure.Persistence.Entities;

public class RefreshToken : BaseEntity
{
  public string Token { get; private set; } = string.Empty;
  public DateTime ExpiresAt { get; private set; }
  public DateTime? RevokedAt { get; private set; }

  public Guid UserId { get; private set; }
  public User User { get; private set; } = null!;

  public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
  public bool IsRevoked => RevokedAt != null;
  public bool IsActive => !IsRevoked && !IsExpired;

  private RefreshToken()
  {
  }

  private RefreshToken(User user, string token, DateTime expiresAt)
  {
    Id = Guid.NewGuid();
    User = user;
    Token = token;
    ExpiresAt = expiresAt;
  }

  public static Result<RefreshToken> Create(User user, TimeSpan lifetime)
  {
    if (user == null)
    {
      return Result.Fail<RefreshToken>("User cannot be empty.");
    }

    if (lifetime <= TimeSpan.Zero)
    {
      return Result.Fail<RefreshToken>("Token lifetime must be greater than zero.");
    }

    var token = GenerateSecureToken();
    var expiresAtUtc = DateTime.UtcNow.Add(lifetime);

    return Result.Ok(new RefreshToken(user, token, expiresAtUtc));
  }

  public Result Revoke()
  {
    if (IsRevoked)
    {
      return Result.Fail("Refresh token is already revoked.");
    }

    RevokedAt = DateTime.UtcNow;

    return Result.Ok();
  }

  private static string GenerateSecureToken()
  {
    var randomBytes = RandomNumberGenerator.GetBytes(64);
    return Convert.ToBase64String(randomBytes);
  }
}
