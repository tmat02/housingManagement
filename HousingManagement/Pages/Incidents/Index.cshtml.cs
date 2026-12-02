using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using HousingManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Incidents;

public class IndexModel(AppDbContext db, OutageService outageService) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool Mine { get; set; }
    [BindProperty(SupportsGet = true)] public bool Overdue { get; set; }
    [BindProperty(SupportsGet = true)] public List<int> EstateIds { get; set; } = new();

    public List<Incident> Incidents { get; set; } = new();
    public List<Estate> Estates { get; set; } = new();
    public IReadOnlyList<MassOutage> Outages { get; set; } = new List<MassOutage>();
    public DateTime Now { get; } = DateTime.UtcNow;

    public IncidentStatus[] Columns { get; } =
    {
        IncidentStatus.Created, IncidentStatus.InProgress, IncidentStatus.Resolved, IncidentStatus.Cancelled
    };

    public string? MyEstateName { get; set; }

    public string EstateName(int id) => Estates.FirstOrDefault(e => e.Id == id)?.Name ?? "";

    public async Task OnGetAsync()
    {
        var isAdmin = User.IsInRole(Roles.Admin);
        var query = db.Incidents
            .Include(i => i.Reporter).Include(i => i.Estate).Include(i => i.Photos).Include(i => i.Worker)
            .AsQueryable();

        if (isAdmin)
        {
            Estates = await db.Estates.OrderBy(e => e.Name).ToListAsync();
            if (EstateIds.Count > 0) query = query.Where(i => EstateIds.Contains(i.EstateId));
        }
        else
        {
            var estateId = User.GetEstateId();
            query = query.Where(i => i.EstateId == estateId);
            MyEstateName = await db.Estates.Where(e => e.Id == estateId).Select(e => e.Name).FirstOrDefaultAsync();
        }

        if (Mine)
        {
            var uid = User.GetId();
            query = query.Where(i => i.ReporterId == uid);
        }

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var like = $"%{Q.Trim()}%";
            query = query.Where(i => EF.Functions.Like(i.Title, like)
                                  || EF.Functions.Like(i.Address, like)
                                  || EF.Functions.Like(i.Location, like));
        }

        var list = await query.ToListAsync();

        // Awarie zbiorcze podnoszą priorytet efektywny zgłoszeń; baner widzi tylko administrator.
        var outages = await outageService.ApplyAsync(list);
        if (isAdmin)
            Outages = EstateIds.Count > 0 ? outages.Where(o => EstateIds.Contains(o.EstateId)).ToList() : outages;

        if (Overdue) list = list.Where(i => SlaRules.IsOverdue(i, Now)).ToList();

        Incidents = list.OrderByDescending(i => i.EffectivePriority).ThenByDescending(i => i.CreatedAt).ToList();
    }
}
