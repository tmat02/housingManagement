using HousingManagement.Data;
using HousingManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Admin;

public class EstatesModel(AppDbContext db) : PageModel
{
    public record EstateRow(int Id, string Name, int UserCount, int IncidentCount);
    public List<EstateRow> Estates { get; set; } = new();

    public async Task OnGetAsync() =>
        Estates = await db.Estates.OrderBy(e => e.Name)
            .Select(e => new EstateRow(e.Id, e.Name, e.Users.Count, e.Incidents.Count))
            .ToListAsync();

    public async Task<IActionResult> OnPostAddAsync(string? name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 120)
            TempData["Error"] = "Podaj nazwę osiedla (do 120 znaków).";
        else if (await db.Estates.AnyAsync(e => e.Name == name))
            TempData["Error"] = "Osiedle o takiej nazwie już istnieje.";
        else
        {
            db.Estates.Add(new Estate { Name = name });
            await db.SaveChangesAsync();
            TempData["Success"] = "Osiedle zostało dodane.";
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRenameAsync(int id, string? name)
    {
        name = name?.Trim();
        var estate = await db.Estates.FindAsync(id);
        if (estate is null) return NotFound();
        if (string.IsNullOrEmpty(name) || name.Length > 120)
            TempData["Error"] = "Podaj nazwę osiedla (do 120 znaków).";
        else if (await db.Estates.AnyAsync(e => e.Name == name && e.Id != id))
            TempData["Error"] = "Osiedle o takiej nazwie już istnieje.";
        else
        {
            estate.Name = name;
            await db.SaveChangesAsync();
            TempData["Success"] = "Nazwa osiedla została zmieniona.";
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var estate = await db.Estates.FindAsync(id);
        if (estate is null) return NotFound();
        if (await db.Users.AnyAsync(u => u.EstateId == id) || await db.Incidents.AnyAsync(i => i.EstateId == id))
            TempData["Error"] = "Nie można usunąć osiedla, do którego przypisani są użytkownicy lub zgłoszenia.";
        else
        {
            db.Estates.Remove(estate);
            await db.SaveChangesAsync();
            TempData["Success"] = "Osiedle zostało usunięte.";
        }
        return RedirectToPage();
    }
}
