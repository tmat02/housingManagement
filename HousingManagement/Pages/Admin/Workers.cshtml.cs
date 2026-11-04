using HousingManagement.Data;
using HousingManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Admin;

public class WorkersModel(AppDbContext db) : PageModel
{
    public record WorkerRow(int Id, string FirstName, string LastName, WorkerSpecialty Specialty, int IncidentCount, int OpenCount);
    public List<WorkerRow> Workers { get; set; } = new();

    public async Task OnGetAsync() =>
        Workers = await db.Workers.OrderBy(w => w.LastName).ThenBy(w => w.FirstName)
            .Select(w => new WorkerRow(w.Id, w.FirstName, w.LastName, w.Specialization, w.Incidents.Count,
                w.Incidents.Count(i => i.Status == IncidentStatus.Created || i.Status == IncidentStatus.InProgress)))
            .ToListAsync();

    private static bool Valid(string? first, string? last, WorkerSpecialty specialty) =>
        !string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(last)
        && first.Trim().Length <= 80 && last.Trim().Length <= 80
        && Enum.IsDefined(specialty);

    public async Task<IActionResult> OnPostAddAsync(string? firstName, string? lastName, WorkerSpecialty specialty)
    {
        if (!Valid(firstName, lastName, specialty))
            TempData["Error"] = "Podaj imię i nazwisko pracownika (do 80 znaków każde) oraz specjalizację.";
        else
        {
            db.Workers.Add(new Worker { FirstName = firstName!.Trim(), LastName = lastName!.Trim(), Specialization = specialty });
            await db.SaveChangesAsync();
            TempData["Success"] = "Pracownik został dodany.";
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditAsync(int id, string? firstName, string? lastName, WorkerSpecialty specialty)
    {
        var w = await db.Workers.FindAsync(id);
        if (w is null) return NotFound();
        if (!Valid(firstName, lastName, specialty))
            TempData["Error"] = "Podaj imię i nazwisko pracownika (do 80 znaków każde) oraz specjalizację.";
        else
        {
            w.FirstName = firstName!.Trim();
            w.LastName = lastName!.Trim();
            w.Specialization = specialty;
            await db.SaveChangesAsync();
            TempData["Success"] = "Dane pracownika zostały zapisane.";
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var w = await db.Workers.Include(x => x.Incidents).FirstOrDefaultAsync(x => x.Id == id);
        if (w is null) return NotFound();
        foreach (var i in w.Incidents) i.WorkerId = null; // zgłoszenia zostają, tylko bez przypisania
        db.Workers.Remove(w);
        await db.SaveChangesAsync();
        TempData["Success"] = "Pracownik został usunięty. Jego zgłoszenia pozostały bez przypisanej osoby.";
        return RedirectToPage();
    }
}
