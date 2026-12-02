using HousingManagement.Data;
using HousingManagement.Models;
using HousingManagement.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Admin;

public class StatsModel(AppDbContext db, OutageService outageService) : PageModel
{
    public record EstateStat(string Name, int Total, Dictionary<IncidentStatus, int> Counts);

    public int Total { get; set; }
    public int Open { get; set; }
    public int CriticalOpen { get; set; }
    public int OverdueCount { get; set; }
    public IReadOnlyList<MassOutage> Outages { get; set; } = new List<MassOutage>();
    public Dictionary<int, string> EstateNames { get; set; } = new();
    public int Last30Days { get; set; }
    public int PendingUsers { get; set; }
    public double? AvgResolutionDays { get; set; }
    public Dictionary<IncidentStatus, int> ByStatus { get; set; } = new();
    public List<EstateStat> ByEstate { get; set; } = new();

    public async Task OnGetAsync()
    {
        var all = Enum.GetValues<IncidentStatus>();

        // Dane są niewielkie – agregujemy w pamięci, aby uniknąć ograniczeń SQLite (np. daty).
        var incidents = await db.Incidents.AsNoTracking()
            .Select(i => new { i.EstateId, i.Status, i.Priority, i.CreatedAt, i.UpdatedAt })
            .ToListAsync();

        Total = incidents.Count;
        ByStatus = all.ToDictionary(s => s, s => incidents.Count(i => i.Status == s));
        Open = ByStatus[IncidentStatus.Created] + ByStatus[IncidentStatus.InProgress];

        // Otwarte zgłoszenia z priorytetem efektywnym (po awarii zbiorczej) – do SLA i licznika krytycznych.
        var openEntities = await db.Incidents.AsNoTracking()
            .Where(i => i.Status == IncidentStatus.Created || i.Status == IncidentStatus.InProgress)
            .ToListAsync();
        Outages = await outageService.ApplyAsync(openEntities);
        var now = DateTime.UtcNow;
        CriticalOpen = openEntities.Count(i => i.EffectivePriority == IncidentPriority.Critical);
        OverdueCount = openEntities.Count(i => SlaRules.IsOverdue(i, now));

        var since = DateTime.UtcNow.AddDays(-30);
        Last30Days = incidents.Count(i => i.CreatedAt >= since);

        var resolved = incidents.Where(i => i.Status == IncidentStatus.Resolved).ToList();
        AvgResolutionDays = resolved.Count == 0 ? null : resolved.Average(i => (i.UpdatedAt - i.CreatedAt).TotalDays);

        PendingUsers = await db.Users.CountAsync(u => !u.IsApproved);

        var estates = await db.Estates.AsNoTracking().OrderBy(e => e.Name).ToListAsync();
        EstateNames = estates.ToDictionary(e => e.Id, e => e.Name);
        ByEstate = estates.Select(e => new EstateStat(
            e.Name,
            incidents.Count(i => i.EstateId == e.Id),
            all.ToDictionary(s => s, s => incidents.Count(i => i.EstateId == e.Id && i.Status == s)))).ToList();
    }
}
