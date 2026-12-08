using System.Text;
using EventSalesDashboard.Core.Entities;
using EventSalesDashboard.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace EventSalesDashboard.Application.Features.Auth;

internal static class EmailConfirmationSender
{
    public static async Task SendAsync(
        User user,
        string clientConfirmUrl,
        UserManager<User> userManager,
        IEmailSender emailSender,
        CancellationToken cancellationToken)
    {
        var rawToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));

        var verificationUrl = $"{clientConfirmUrl}?userId={user.Id}&token={encodedToken}";

        await SendLinkAsync(
            user.Email!,
            verificationUrl,
            emailSender,
            cancellationToken);
    }

    public static async Task SendSignupAsync(
        string email,
        Uri clientConfirmUrl,
        string rawToken,
        IEmailSender emailSender,
        CancellationToken cancellationToken)
    {
        var builder = new UriBuilder(clientConfirmUrl);
        var existingQuery = builder.Query.TrimStart('?');

        builder.Query = string.IsNullOrWhiteSpace(existingQuery)
            ? $"token={rawToken}"
            : $"{existingQuery}&token={rawToken}";

        await SendLinkAsync(
            email,
            builder.Uri.ToString(),
            emailSender,
            cancellationToken);
    }

    private static async Task SendLinkAsync(
        string email,
        string verificationUrl,
        IEmailSender emailSender,
        CancellationToken cancellationToken)
    {
        await emailSender.SendEmailAsync(
            email,
            "Confirm your email",
            EmailConfirmationTemplate.Render(verificationUrl),
            cancellationToken);
    }
}
