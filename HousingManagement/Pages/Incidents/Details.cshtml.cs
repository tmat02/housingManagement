using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using HousingManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Incidents;

public class DetailsModel(AppDbContext db, IFileStorage storage, OutageService outageService) : PageModel
{
    public Incident Incident { get; set; } = null!;
    public List<Worker> Workers { get; set; } = new();
    public MassOutage? Outage { get; set; }
    public WorkerSuggestion? Suggestion { get; set; }
    public DateTime Now { get; } = DateTime.UtcNow;

    private async Task<Incident?> LoadAsync(int id)
    {
        var incident = await db.Incidents
            .Include(i => i.Estate).Include(i => i.Reporter).Include(i => i.Worker)
            .Include(i => i.Photos).Include(i => i.Comments).ThenInclude(c => c.Author)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (incident is null) return null;
        if (!User.IsInRole(Roles.Admin) && incident.EstateId != User.GetEstateId()) return null; // brak dostępu = 404
        return incident;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var incident = await LoadAsync(id);
        if (incident is null) return NotFound();
        Incident = incident;

        var outages = await outageService.ApplyAsync(new[] { incident });
        Outage = outages.FirstOrDefault(o => o.IncidentIds.Contains(incident.Id));

        if (User.IsInRole(Roles.Admin))
        {
            Workers = await db.Workers.OrderBy(w => w.LastName).ThenBy(w => w.FirstName).ToListAsync();
            if (incident.WorkerId is null) Suggestion = await SuggestAsync(incident);
        }
        return Page();
    }

    private async Task<WorkerSuggestion?> SuggestAsync(Incident incident)
    {
        var load = await db.Workers.AsNoTracking()
            .Select(w => new WorkerLoad(
                w.Id, w.FirstName + " " + w.LastName, w.Specialization,
                w.Incidents.Count(i => i.Status == IncidentStatus.Created || i.Status == IncidentStatus.InProgress)))
            .ToListAsync();
        return WorkerAssignmentRules.Suggest(incident.Title, incident.Description, load);
    }

    // Poniższe akcje dostępne tylko dla administratora.
    public async Task<IActionResult> OnPostStatusAsync(int id, IncidentStatus newStatus, string? comment)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        var incident = await db.Incidents.FindAsync(id);
        if (incident is null) return NotFound();
        if (!Enum.IsDefined(newStatus)) return BadRequest();

        var error = StatusRules.Validate(incident.Status, newStatus, comment);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToPage(new { id });
        }

        var text = comment?.Trim();
        if (!string.IsNullOrEmpty(text))
            db.IncidentComments.Add(new IncidentComment { IncidentId = id, AuthorId = User.GetId(), Text = text });

        incident.Status = newStatus;
        incident.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Status zgłoszenia został zmieniony.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAssignSuggestedAsync(int id)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        var incident = await db.Incidents.FindAsync(id);
        if (incident is null) return NotFound();

        // Sugestię liczymy ponownie po stronie serwera – nie ufamy danym z formularza.
        var suggestion = await SuggestAsync(incident);
        if (suggestion is null)
        {
            TempData["Error"] = "Brak pracowników do przypisania. Dodaj ich w zakładce Pracownicy.";
            return RedirectToPage(new { id });
        }

        incident.WorkerId = suggestion.WorkerId;
        incident.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Przypisano sugerowanego pracownika: {suggestion.Name}.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAssignAsync(int id, int? workerId)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        var incident = await db.Incidents.FindAsync(id);
        if (incident is null) return NotFound();
        if (workerId.HasValue && !await db.Workers.AnyAsync(w => w.Id == workerId))
            return BadRequest();

        incident.WorkerId = workerId;
        incident.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = workerId.HasValue ? "Pracownik odpowiedzialny został przypisany." : "Przypisanie pracownika zostało usunięte.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostPriorityAsync(int id, IncidentPriority priority)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        var incident = await db.Incidents.FindAsync(id);
        if (incident is null) return NotFound();
        if (!Enum.IsDefined(priority)) return BadRequest();

        incident.Priority = priority;
        incident.PriorityIsAuto = false;
        incident.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Priorytet został zmieniony ręcznie.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAutoPriorityAsync(int id)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        var incident = await db.Incidents.FindAsync(id);
        if (incident is null) return NotFound();

        incident.Priority = IncidentPriorityRules.Suggest(incident.Title, incident.Description).Priority;
        incident.PriorityIsAuto = true;
        incident.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Priorytet został ustawiony automatycznie.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCommentAsync(int id, string? text)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        var incident = await db.Incidents.FindAsync(id);
        if (incident is null) return NotFound();

        text = text?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 2000)
        {
            TempData["Error"] = "Komentarz musi mieć od 1 do 2000 znaków.";
            return RedirectToPage(new { id });
        }

        db.IncidentComments.Add(new IncidentComment { IncidentId = id, AuthorId = User.GetId(), Text = text });
        incident.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Komentarz został dodany.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!User.IsInRole(Roles.Admin)) return Forbid();
        var incident = await db.Incidents.Include(i => i.Photos).FirstOrDefaultAsync(i => i.Id == id);
        if (incident is null) return NotFound();

        foreach (var p in incident.Photos) storage.Delete(p.StoredFileName);
        db.Incidents.Remove(incident);
        await db.SaveChangesAsync();

        TempData["Success"] = "Zgłoszenie zostało usunięte.";
        return RedirectToPage("Index");
    }
}
