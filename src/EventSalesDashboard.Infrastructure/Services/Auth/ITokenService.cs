using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Persistence.Entities;
using FluentResults;

namespace EventSalesDashboard.Infrastructure.Services.Auth;

public interface ITokenService
{
  string GenerateToken(User user);
  Result<(RefreshToken RefreshToken, string AccessToken)> GenerateTokensPair(User user);
}
