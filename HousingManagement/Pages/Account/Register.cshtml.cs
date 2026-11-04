using System.ComponentModel.DataAnnotations;
using HousingManagement.Data;
using HousingManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Account;

[AllowAnonymous]
public class RegisterModel(AppDbContext db, IPasswordHasher<User> hasher) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    public List<Estate> Estates { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Wybierz osiedle.")]
        public int? EstateId { get; set; }

        [Required(ErrorMessage = "Podaj imię."), StringLength(80)]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Podaj nazwisko."), StringLength(80)]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Podaj adres."), StringLength(200)]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Podaj telefon."), StringLength(30), Phone(ErrorMessage = "Niepoprawny numer telefonu.")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Podaj e-mail."), EmailAddress(ErrorMessage = "Niepoprawny adres e-mail."), StringLength(200)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Podaj hasło."), StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi mieć co najmniej 8 znaków.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Compare(nameof(Password), ErrorMessage = "Hasła nie są takie same."), DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }

    private async Task LoadEstatesAsync() => Estates = await db.Estates.OrderBy(e => e.Name).ToListAsync();

    public async Task OnGetAsync() => await LoadEstatesAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadEstatesAsync();
        if (Input.EstateId is not null && !Estates.Any(e => e.Id == Input.EstateId))
            ModelState.AddModelError("Input.EstateId", "Wybrane osiedle nie istnieje.");

        var email = Input.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError("Input.Email", "Konto z tym adresem e-mail już istnieje.");

        if (!ModelState.IsValid) return Page();

        // Rejestracja tworzy WYŁĄCZNIE zwykłe konto użytkownika, wymagające akceptacji administratora.
        var user = new User
        {
            Email = email,
            FirstName = Input.FirstName.Trim(),
            LastName = Input.LastName.Trim(),
            Address = Input.Address.Trim(),
            Phone = Input.Phone.Trim(),
            EstateId = Input.EstateId!.Value,
            Role = Roles.User,
            IsApproved = false
        };
        user.PasswordHash = hasher.HashPassword(user, Input.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        TempData["Success"] = "Konto zostało utworzone i oczekuje na akceptację administratora. Po akceptacji będziesz mógł się zalogować.";
        return RedirectToPage("Login");
    }
}
