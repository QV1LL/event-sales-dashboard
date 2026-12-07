using EventSalesDashboard.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace EventSalesDashboard.Infrastructure.Services.Auth;

public sealed class EmailConfirmedHandler(UserManager<User> userManager)
    : AuthorizationHandler<EmailConfirmedRequirement>
{
  protected override async Task HandleRequirementAsync(
      AuthorizationHandlerContext context,
      EmailConfirmedRequirement requirement)
  {
    var user = await userManager.GetUserAsync(context.User);

    if (user?.EmailConfirmed == true)
      context.Succeed(requirement);
  }
}
