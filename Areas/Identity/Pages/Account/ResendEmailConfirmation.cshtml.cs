using System.ComponentModel.DataAnnotations;
using CadenceStore.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CadenceStore.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ResendEmailConfirmationModel(
    UserManager<IdentityUser> userManager,
    IEmailSender emailSender) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? StatusMessage { get; set; }

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            ModelState.AddModelError("Input.Email", "No account found with this email.");
            return Page();
        }

        if (await userManager.IsEmailConfirmedAsync(user))
        {
            ModelState.AddModelError("Input.Email", "This email is already confirmed. You can log in.");
            return Page();
        }

        await AccountEmailHelper.SendConfirmationEmailAsync(
            userManager,
            emailSender,
            Url,
            Request.Scheme,
            user,
            email);

        StatusMessage = "Confirmation email sent. Check your inbox.";
        return Page();
    }
}
