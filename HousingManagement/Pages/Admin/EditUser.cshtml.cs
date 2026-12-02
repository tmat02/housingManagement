using System.ComponentModel.DataAnnotations;
using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Admin;

public class EditUserModel(AppDbContext db, IPasswordHasher<User> hasher) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    public List<Estate> Estates { get; set; } = new();
    public bool IsSelf { get; set; }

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

        [Required]
        public string Role { get; set; } = Roles.User;

        public bool IsApproved { get; set; }
        public bool IsBlocked { get; set; }

        [StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi mieć co najmniej 8 znaków.")]
        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }
    }

    private async Task LoadEstatesAsync() => Estates = await db.Estates.OrderBy(e => e.Name).ToListAsync();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (u is null) return NotFound();
        IsSelf = u.Id == User.GetId();
        await LoadEstatesAsync();
        Input = new InputModel
        {
            EstateId = u.EstateId, FirstName = u.FirstName, LastName = u.LastName, Address = u.Address,
            Phone = u.Phone, Email = u.Email, Role = u.Role, IsApproved = u.IsApproved, IsBlocked = u.IsBlocked
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var u = await db.Users.FindAsync(id);
        if (u is null) return NotFound();
        IsSelf = u.Id == User.GetId();
        await LoadEstatesAsync();

        // Własne konto: wyłączone pole roli nie jest wysyłane, więc wartość bierzemy z bazy.
        if (IsSelf)
        {
            Input.Role = u.Role;
            ModelState.Remove("Input.Role");
        }
        if (Input.Role != Roles.User && Input.Role != Roles.Admin)
            ModelState.AddModelError("Input.Role", "Niepoprawna rola.");
        if (Input.EstateId is not null && !Estates.Any(e => e.Id == Input.EstateId))
            ModelState.AddModelError("Input.EstateId", "Wybrane osiedle nie istnieje.");

        var email = Input.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(x => x.Email == email && x.Id != id))
            ModelState.AddModelError("Input.Email", "Inne konto używa już tego adresu e-mail.");

        // Własne konto: nie można odebrać sobie uprawnień ani się zablokować.
        if (IsSelf)
        {
            Input.IsApproved = true;
            Input.IsBlocked = false;
        }
        if (Input.Role == Roles.Admin) Input.IsBlocked = false;

        if (!ModelState.IsValid) return Page();

        u.EstateId = Input.EstateId!.Value;
        u.FirstName = Input.FirstName.Trim();
        u.LastName = Input.LastName.Trim();
        u.Address = Input.Address.Trim();
        u.Phone = Input.Phone.Trim();
        u.Email = email;
        u.Role = Input.Role;
        u.IsApproved = Input.IsApproved;
        u.IsBlocked = Input.IsBlocked;
        if (!string.IsNullOrWhiteSpace(Input.NewPassword))
            u.PasswordHash = hasher.HashPassword(u, Input.NewPassword);

        await db.SaveChangesAsync();
        TempData["Success"] = $"Dane konta {u.FullName} zostały zapisane.";
        return RedirectToPage("Users");
    }
}
