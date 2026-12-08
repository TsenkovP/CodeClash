using System.Security.Claims;
using CodeClash.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ExternalLoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> signInManager;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly RoleManager<IdentityRole> roleManager;

    public ExternalLoginModel(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        this.signInManager = signInManager;
        this.userManager = userManager;
        this.roleManager = roleManager;
    }

    public IActionResult OnGet() => RedirectToPage("./Login");

    public IActionResult OnPost(string provider, string? returnUrl = null)
    {
        var redirectUrl = Url.Page("./ExternalLogin", pageHandler: "Callback", values: new { returnUrl });
        var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return new ChallengeResult(provider, properties);
    }

    public async Task<IActionResult> OnGetCallbackAsync(string? returnUrl = null, string? remoteError = null)
    {
        returnUrl ??= Url.Content("~/");
        if (remoteError != null)
        {
            TempData["ErrorMessage"] = $"Грешка от външния доставчик: {remoteError}";
            return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
        }

        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            TempData["ErrorMessage"] = "Грешка при зареждане на данните от Google.";
            return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
        }

        // 1. Ако потребителят вече е влизал с Google преди -> влиза директно
        var signInResult = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);

        if (signInResult.Succeeded)
        {
            return LocalRedirect(returnUrl);
        }

        // 2. Извличаме имейл, име и фамилия от Google claims
        string? email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["ErrorMessage"] = "Google акаунтът не предостави имейл адрес.";
            return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
        }

        string firstName = info.Principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty;
        string lastName = info.Principal.FindFirstValue(ClaimTypes.Surname) ?? string.Empty;

        if (string.IsNullOrWhiteSpace(firstName))
        {
            string fullName = info.Principal.FindFirstValue(ClaimTypes.Name) ?? email.Split('@')[0];
            var parts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            firstName = parts.Length > 0 ? parts[0] : "Участник";
            if (string.IsNullOrWhiteSpace(lastName) && parts.Length > 1)
            {
                lastName = parts[1];
            }
        }

        // 3. Проверяваме дали вече има локален потребител с този имейл; ако няма -> създаваме нов
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = firstName.Length > 50 ? firstName[..50] : firstName,
                LastName = lastName.Length > 50 ? lastName[..50] : lastName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", createResult.Errors.Select(e => e.Description));
                return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
            }

            if (await roleManager.RoleExistsAsync(UserRoleName))
            {
                await userManager.AddToRoleAsync(user, UserRoleName);
            }
        }

        await userManager.AddLoginAsync(user, info);
        await signInManager.SignInAsync(user, isPersistent: false);

        return LocalRedirect(returnUrl);
    }
}
