using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EventSalesDashboard.Infrastructure.Identity;

public class JwtProvider(IOptions<JwtOptions> options) : IJwtProvider
{
  private readonly JwtOptions _jwtOptions = options.Value;

  public string GenerateToken(User user, IList<string> roles)
  {
    var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
        new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
    };

    foreach (var role in roles)
      claims.Add(new Claim(ClaimTypes.Role, role));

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

