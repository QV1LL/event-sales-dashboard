using EventSalesDashboard.Core.Entities;

namespace EventSalesDashboard.Infrastructure.Identity;

public interface IJwtProvider
{
  string GenerateToken(User user, IList<string> roles);
}
