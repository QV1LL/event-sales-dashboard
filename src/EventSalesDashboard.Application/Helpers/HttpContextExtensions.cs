using EventSalesDashboard.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Http;

namespace EventSalesDashboard.Application.Helpers;

public static class HttpContextExtensions
{
  private const string RefreshTokenKey = "refreshToken";
  public static void SetRefreshTokenCookie(this HttpContext httpContext, RefreshToken refreshToken)
  {
    httpContext.Response.Cookies.Append(
        RefreshTokenKey,
        refreshToken.Token,
        new CookieOptions
        {
          HttpOnly = true,
          Secure = true,
          SameSite = SameSiteMode.Lax,
          Expires = refreshToken.ExpiresAt,
          Path = "/api/auth"
        });
  }

  public static string? GetRefreshTokenCookie(this HttpContext httpContext)
  {
    return httpContext.Request.Cookies[RefreshTokenKey];
  }

  public static void DeleteRefreshTokenCookie(this HttpContext httpContext)
  {
    httpContext.Response.Cookies.Delete(RefreshTokenKey);
  }
}
