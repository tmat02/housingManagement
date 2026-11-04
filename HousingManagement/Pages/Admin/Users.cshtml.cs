using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using HousingManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Admin;

public class UsersModel(AppDbContext db, IFileStorage storage) : PageModel
{
    public List<User> Pending { get; set; } = new();
    public List<User> Active { get; set; } = new();
    public List<User> Admins { get; set; } = new();
    public List<User> Blocked { get; set; } = new();

    public async Task OnGetAsync()
    {
        var all = await db.Users.Include(u => u.Estate).OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
        Pending = all.Where(u => !u.IsApproved && !u.IsBlocked).OrderBy(u => u.CreatedAt).ToList();
        Active = all.Where(u => u.IsApproved && !u.IsBlocked && u.Role != Roles.Admin).ToList();
        Admins = all.Where(u => u.Role == Roles.Admin).ToList();
        Blocked = all.Where(u => u.IsBlocked && u.Role != Roles.Admin).ToList();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id)
    {
        var u = await db.Users.FindAsync(id);
        if (u is null) return NotFound();
        u.IsApproved = true;
        u.IsBlocked = false;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Konto {u.FullName} zostało zaakceptowane.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostBlockAsync(int id)
    {
        var u = await db.Users.FindAsync(id);
        if (u is null) return NotFound();
        if (u.Role == Roles.Admin || u.Id == User.GetId()) return BadRequest();
        u.IsBlocked = true;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Konto {u.FullName} zostało zablokowane. Użytkownik nie może się logować.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUnblockAsync(int id)
    {
        var u = await db.Users.FindAsync(id);
        if (u is null) return NotFound();
        u.IsBlocked = false;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Konto {u.FullName} zostało odblokowane.";
        return RedirectToPage();
    }

    // Usuwa konto razem z jego zgłoszeniami (i zdjęciami) oraz komentarzami.
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var u = await db.Users.FindAsync(id);
        if (u is null) return NotFound();
        if (u.Role == Roles.Admin || u.Id == User.GetId()) return BadRequest();

        var incidents = await db.Incidents.Include(i => i.Photos).Where(i => i.ReporterId == id).ToListAsync();
        foreach (var p in incidents.SelectMany(i => i.Photos)) storage.Delete(p.StoredFileName);
        db.IncidentComments.RemoveRange(db.IncidentComments.Where(c => c.AuthorId == id));
        db.Incidents.RemoveRange(incidents);
        db.Users.Remove(u);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Konto {u.FullName} zostało usunięte (wraz z {incidents.Count} zgłoszeniami).";
        return RedirectToPage();
    }
}
