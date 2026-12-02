using System.ComponentModel.DataAnnotations;
using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using HousingManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Incidents;

public class CreateModel(AppDbContext db, IFileStorage storage) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty] public List<IFormFile> Photos { get; set; } = new();

    public int MaxFiles => storage.Options.MaxFilesPerIncident;
    public int MaxMb => storage.Options.MaxFileSizeMb;

    public class InputModel
    {
        [Required(ErrorMessage = "Podaj tytuł."), StringLength(150)]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Opisz problem."), StringLength(4000)]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Podaj adres."), StringLength(200)]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Podaj miejsce występowania problemu."), StringLength(200)]
        public string Location { get; set; } = "";
    }

    public async Task OnGetAsync()
    {
        // Podpowiedz adres użytkownika
        var me = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == User.GetId());
        Input.Address = me?.Address ?? "";
    }

    // Podgląd na żywo (wywoływany z formularza): sugerowany priorytet + możliwe duplikaty.
    public async Task<IActionResult> OnGetPreviewAsync(string? title, string? description, string? address, string? location)
    {
        var suggestion = IncidentPriorityRules.Suggest(title, description);

        var estateId = User.GetEstateId();
        var open = await db.Incidents.AsNoTracking()
            .Where(i => i.EstateId == estateId
                     && (i.Status == IncidentStatus.Created || i.Status == IncidentStatus.InProgress))
            .Select(i => new IncidentSnapshot(i.Id, i.Title, i.Address, i.Location))
            .ToListAsync();

        var duplicates = DuplicateDetector
            .Find(new IncidentSnapshot(0, title ?? "", address ?? "", location ?? ""), open)
            .Select(d => new { id = d.Id, title = d.Title, url = Url.Page("/Incidents/Details", new { id = d.Id }) })
            .ToList();

        return new JsonResult(new
        {
            priority = suggestion.Priority.ToString(),
            label = suggestion.Priority.ToPl(),
            css = suggestion.Priority.Css(),
            reasons = suggestion.Reasons,
            duplicates
        });
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var files = Photos.Where(f => f.Length > 0 || !string.IsNullOrEmpty(f.FileName)).ToList();

        if (files.Count > storage.Options.MaxFilesPerIncident)
            ModelState.AddModelError(string.Empty, $"Możesz dodać maksymalnie {storage.Options.MaxFilesPerIncident} zdjęć.");
        foreach (var f in files)
        {
            var err = storage.Validate(f);
            if (err is not null) ModelState.AddModelError(string.Empty, err);
        }
        if (!ModelState.IsValid) return Page();

        var incident = new Incident
        {
            Title = Input.Title.Trim(),
            Description = Input.Description.Trim(),
            Address = Input.Address.Trim(),
            Location = Input.Location.Trim(),
            Status = IncidentStatus.Created,
            Priority = IncidentPriorityRules.Suggest(Input.Title, Input.Description).Priority,
            PriorityIsAuto = true,
            ReporterId = User.GetId(),
            EstateId = User.GetEstateId()
        };

        foreach (var f in files)
        {
            var stored = await storage.SaveAsync(f);
            incident.Photos.Add(new IncidentPhoto
            {
                StoredFileName = stored,
                OriginalFileName = Path.GetFileName(f.FileName)
            });
        }

        db.Incidents.Add(incident);
        await db.SaveChangesAsync();

        TempData["Success"] = "Zgłoszenie zostało utworzone.";
        return RedirectToPage("Details", new { id = incident.Id });
    }
}
