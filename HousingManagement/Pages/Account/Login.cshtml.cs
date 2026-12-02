using System.ComponentModel.DataAnnotations;
using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Account;

[AllowAnonymous]
public class LoginModel(AppDbContext db, IPasswordHasher<User> hasher) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Podaj e-mail."), EmailAddress(ErrorMessage = "Niepoprawny adres e-mail.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Podaj hasło."), DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true ? RedirectToPage("/Incidents/Index") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var email = Input.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, Input.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Nieprawidłowy e-mail lub hasło.");
            return Page();
        }

        if (user.IsBlocked)
        {
            ModelState.AddModelError(string.Empty, "Twoje konto zostało zablokowane przez administratora. Skontaktuj się z administracją osiedla.");
            return Page();
        }

        if (!user.IsApproved)
        {
            ModelState.AddModelError(string.Empty, "Twoje konto oczekuje na akceptację administratora.");
            return Page();
        }

        await AuthHelper.SignInUserAsync(HttpContext, user);

        if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl)) return LocalRedirect(ReturnUrl);
        return RedirectToPage("/Incidents/Index");
    }
}
