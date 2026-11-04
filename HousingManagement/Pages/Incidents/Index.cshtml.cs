using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Pages.Incidents;

public class IndexModel(AppDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool Mine { get; set; }
    [BindProperty(SupportsGet = true)] public List<int> EstateIds { get; set; } = new();

    public List<Incident> Incidents { get; set; } = new();
    public List<Estate> Estates { get; set; } = new();

    public IncidentStatus[] Columns { get; } =
    {
        IncidentStatus.Created, IncidentStatus.InProgress, IncidentStatus.Resolved, IncidentStatus.Cancelled
    };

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

        Incidents = await query.OrderByDescending(i => i.Priority).ThenByDescending(i => i.CreatedAt).ToListAsync();
    }
}
