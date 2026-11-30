using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace CadenceStore.Helpers;

public static class AccountEmailHelper
{
    public static async Task SendConfirmationEmailAsync(
        UserManager<IdentityUser> userManager,
        IEmailSender emailSender,
        IUrlHelper url,
        string scheme,
        IdentityUser user,
        string email,
        string? returnUrl = null)
    {
        var userId = await userManager.GetUserIdAsync(user);
        var code = await userManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

        object routeValues = returnUrl is null
            ? new { area = "Identity", userId, code }
            : new { area = "Identity", userId, code, returnUrl };

        var callbackUrl = url.Page(
            "/Account/ConfirmEmail",
            pageHandler: null,
            values: routeValues,
            protocol: scheme);

        var encodedUrl = HtmlEncoder.Default.Encode(callbackUrl!);
        await emailSender.SendEmailAsync(
            email,
            "Confirm your Sonnet account",
            BuildConfirmationHtml(encodedUrl));
    }

    private static string BuildConfirmationHtml(string encodedUrl) =>
        $"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <title>Confirm your Sonnet account</title>
        </head>
        <body style="margin:0;padding:32px 16px;background-color:#f7f6f2;color:#162623;font-family:'Segoe UI',Helvetica,Arial,sans-serif;">
            <table cellpadding="0" cellspacing="0" border="0" width="100%" style="max-width:520px;margin:0 auto;background-color:#ffffff;border:1px solid #d8ddd8;border-radius:4px;overflow:hidden;">
                <tr>
                    <td style="background-color:#162623;padding:20px 28px;">
                        <span style="font-family:Georgia,'Times New Roman',serif;font-size:20px;font-weight:700;letter-spacing:3px;color:#f7f6f2;">SONNET</span>
                    </td>
                </tr>
                <tr>
                    <td style="padding:28px;">
                        <h1 style="margin:0 0 12px;font-family:Georgia,'Times New Roman',serif;font-size:24px;font-weight:600;line-height:1.2;color:#162623;">Confirm your email</h1>
                        <p style="margin:0 0 22px;font-size:15px;line-height:1.55;color:#52605c;">Finish setting up your Sonnet account by confirming your email address below.</p>
                        <p style="margin:0 0 24px;">
                            <a href="{encodedUrl}" style="display:inline-block;background-color:#162623;color:#f7f6f2;text-decoration:none;font-size:14px;font-weight:600;padding:12px 22px;border-radius:4px;">Confirm account</a>
                        </p>
                        <p style="margin:0;padding-top:16px;border-top:1px solid #d8ddd8;font-size:12px;line-height:1.55;color:#52605c;word-break:break-all;">
                            If the button does not work, copy this link into your browser:<br />
                            <a href="{encodedUrl}" style="color:#162623;">{encodedUrl}</a>
                        </p>
                    </td>
                </tr>
                <tr>
                    <td style="background-color:#f7f6f2;border-top:1px solid #d8ddd8;padding:14px 28px;font-size:12px;line-height:1.4;color:#52605c;">
                        If you did not create a Sonnet account, you can ignore this email.
                    </td>
                </tr>
            </table>
        </body>
        </html>
        """;
}
