using HousingManagement.Data;
using HousingManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Services;

/// <summary>
/// Łączy detektor awarii zbiorczych z bazą: wykrywa awarie wśród otwartych zgłoszeń
/// i oznacza przekazane zgłoszenia (InMassOutage + podniesiony priorytet efektywny).
/// </summary>
public class OutageService(AppDbContext db)
{
    public async Task<IReadOnlyList<MassOutage>> ApplyAsync(IEnumerable<Incident> incidents)
    {
        var open = await db.Incidents.AsNoTracking()
            .Where(i => i.Status == IncidentStatus.Created || i.Status == IncidentStatus.InProgress)
            .Select(i => new OutageSnapshot(i.Id, i.EstateId, i.Title, i.Description, i.Address, i.CreatedAt))
            .ToListAsync();

        var outages = MassOutageDetector.Detect(open);
        var members = outages.SelectMany(o => o.IncidentIds).ToHashSet();

        foreach (var incident in incidents)
        {
            if (!members.Contains(incident.Id)) continue;
            incident.InMassOutage = true;
            incident.EffectivePriorityOverride = IncidentPriorityRules.Escalate(incident.Priority);
        }
        return outages;
    }
}
