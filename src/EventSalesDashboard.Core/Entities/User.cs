using FluentResults;
using Microsoft.AspNetCore.Identity;

namespace EventSalesDashboard.Core.Entities;

public class User : IdentityUser<Guid>
{
  private User()
  {
  }

  private User(string username, string email)
  {
    Id = Guid.NewGuid();
    Email = email;
    UserName = username;
  }

  public static Result<User> Create(string username, string email)
  {
    if (string.IsNullOrWhiteSpace(username))
      return Result.Fail<User>("Username cannot be empty.");

    if (string.IsNullOrWhiteSpace(email))
      return Result.Fail<User>("Email cannot be empty.");

    if (!email.Contains('@'))
      return Result.Fail<User>("Email format is invalid.");

    var user = new User(username, email);

    return Result.Ok(user);
  }
}
