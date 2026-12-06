using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Options;
using EventSalesDashboard.Infrastructure.Persistence.Entities;
using FluentResults;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EventSalesDashboard.Infrastructure.Services.Auth;

public class TokenService(IOptions<JwtOptions> options) : ITokenService
{
  private readonly JwtOptions _jwtOptions = options.Value;

  public Result<(RefreshToken RefreshToken, string AccessToken)> GenerateTokensPair(User user)
  {
    var refreshTokenResult = RefreshToken.Create(user, TimeSpan.FromDays(_jwtOptions.RefreshTokenExpriresInDays));

    if (refreshTokenResult.IsFailed)
      return refreshTokenResult.ToResult();

    var accessToken = GenerateToken(user);

    return (refreshTokenResult.Value, accessToken);
  }

  public string GenerateToken(User user)
  {
    var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
        new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
    };

    var key = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(_jwtOptions.Key));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: _jwtOptions.Issuer,
        audience: _jwtOptions.Audience,
        claims: claims,
        expires: DateTime.UtcNow.AddMinutes(_jwtOptions.ExpiresInMinutes),
        signingCredentials: credentials);

    return new JwtSecurityTokenHandler().WriteToken(token);
  }
}

