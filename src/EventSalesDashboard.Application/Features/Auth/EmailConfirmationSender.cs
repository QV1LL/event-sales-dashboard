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

        await emailSender.SendEmailAsync(
            user.Email!,
            "Confirm your email",
            EmailConfirmationTemplate.Render(verificationUrl),
            cancellationToken);
    }
}
