using System.Text.Encodings.Web;

namespace EventSalesDashboard.Infrastructure.Services.Email;

public static class EmailConfirmationTemplate
{
  public static string Render(string verificationUrl)
  {
    var link = HtmlEncoder.Default.Encode(verificationUrl);

    return $$"""
      <!doctype html>
      <html lang="en">
      <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>Confirm your Tiqora email</title>
      </head>
      <body style="margin:0; padding:0; background-color:#160e24;">
        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" bgcolor="#160e24"
          style="width:100%; table-layout:fixed;">
          <tr>
            <td align="center" style="padding:32px 12px;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0"
                style="width:100%; max-width:560px; table-layout:fixed; border-collapse:separate;">
                <tr>
                  <td bgcolor="#30184a" style="padding:28px 16px; padding:28px clamp(16px, 5vw, 34px);
                    border:1px solid #9671b6; border-right:0; border-radius:14px 0 0 14px; background-color:#30184a;
                    background-image:radial-gradient(circle at top right, #160e24 0 8px, transparent 9px),
                    radial-gradient(circle at bottom right, #160e24 0 8px, transparent 9px),
                    linear-gradient(145deg,#241332,#48246d); color:#fff5ff; font-family:Arial,sans-serif;">
                    <p style="margin:0 0 20px; color:#f2d7ff; font-family:Georgia,serif; font-style:italic;
                      font-size:28px; font-weight:bold; line-height:1.12;">Tiqora</p>
                    <h1 style="margin:0 0 12px; color:#fff5ff; font-family:Georgia,serif;
                      font-style:italic; font-size:26px; line-height:1.2;">Confirm your email</h1>
                    <p style="margin:0 0 22px; color:#f4e9ff; font-size:16px; line-height:1.5;">
                      Welcome to Tiqora, a platform for discovering events and reserving tickets.
                      Confirm your email address to finish setting up your account.
                    </p>
                    <table role="presentation" cellspacing="0" cellpadding="0">
                      <tr>
                        <td bgcolor="#f6f987" style="background-color:#f6f987; border-radius:9px;">
                          <a href="{{link}}" style="display:inline-block; padding:0 16px; color:#211337;
                            font-size:15px; font-weight:bold; line-height:46px; text-decoration:none;">Confirm email</a>
                        </td>
                      </tr>
                    </table>
                    <p style="margin:22px 0 0; color:#e0cfec; font-size:13px; line-height:1.5;">
                      If you didn’t sign up for Tiqora, you can ignore this email.
                    </p>
                  </td>
                  <td aria-hidden="true" align="center" valign="middle" width="58" bgcolor="#542988"
                    style="width:58px; border:1px solid #9671b6; border-left:1px dashed #d7b7ee;
                    border-radius:0 14px 14px 0; background-color:#542988;
                    background-image:radial-gradient(circle at top left, #160e24 0 8px, transparent 9px),
                    radial-gradient(circle at bottom left, #160e24 0 8px, transparent 9px),
                    linear-gradient(155deg,#673694,#442565);">
                    <div style="width:27px; height:24px; margin:0 auto; font-size:0; line-height:0;
                      background-color:#f2d7ff; background-image:repeating-linear-gradient(90deg,
                      #f2d7ff 0 2px,#542988 2px 5px,#f2d7ff 5px 6px,#542988 6px 8px);">&nbsp;</div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
        </table>
      </body>
      </html>
      """;
  }
}

