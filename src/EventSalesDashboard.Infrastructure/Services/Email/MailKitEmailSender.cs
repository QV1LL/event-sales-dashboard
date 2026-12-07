using EventSalesDashboard.Infrastructure.Options;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EventSalesDashboard.Infrastructure.Services.Email;

public class MailKitEmailSender(IOptions<EmailOptions> emailOptions) : IEmailSender
{
  private readonly EmailOptions _options = emailOptions.Value;

  public async Task SendEmailAsync(
      string toEmail,
      string subject,
      string htmlBody,
      CancellationToken cancellationToken = default)
  {
    var message = new MimeMessage();
    message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
    message.To.Add(MailboxAddress.Parse(toEmail));
    message.Subject = subject;

    var bodyBuilder = new BodyBuilder
    {
      HtmlBody = htmlBody
    };
    message.Body = bodyBuilder.ToMessageBody();

    using var client = new SmtpClient();

    await client.ConnectAsync(_options.Host, _options.Port, _options.SocketOptions, cancellationToken);
    await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);
    await client.SendAsync(new SmtpSendRequest(message), cancellationToken);
    await client.DisconnectAsync(true, cancellationToken);
  }
}
