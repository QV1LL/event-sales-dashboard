using System.ComponentModel.DataAnnotations;
using MailKit.Security;

namespace EventSalesDashboard.Infrastructure.Options;

public class EmailOptions
{
  public const string SectionName = "Email";

  [Required]
  public required string Host { get; init; }

  [Required, Range(1, 65535)]
  public required int Port { get; init; }
  [Required]
  public required string Username { get; init; }
  [Required]
  public required string Password { get; init; }

  [Required]
  public required string FromName { get; init; }

  [Required, EmailAddress]
  public required string FromAddress { get; init; }

  public SecureSocketOptions SocketOptions { get; init; } = SecureSocketOptions.Auto;
}
