using System.Text.RegularExpressions;
using HousingManagement.Models;

namespace HousingManagement.Services;

public record OutageSnapshot(int Id, int EstateId, string Title, string Description, string Address, DateTime CreatedAt);

public record MassOutage(int EstateId, string Address, OutageKind Kind, IReadOnlyList<int> IncidentIds)
{
    public int Count => IncidentIds.Count;
}

/// <summary>
/// Reguła biznesowa: wykrywanie awarii zbiorczej.
/// Jeśli co najmniej 3 otwarte zgłoszenia tego samego rodzaju (brak prądu / wody / ogrzewania / gazu)
/// dotyczą tego samego budynku (adresu) i zostały utworzone w ciągu 24 godzin,
/// system uznaje to za awarię zbiorczą. Priorytet takich zgłoszeń jest podnoszony (patrz Escalate).
/// </summary>
public static class MassOutageDetector
{
    public const int MinIncidents = 3;
    public static readonly TimeSpan Window = TimeSpan.FromHours(24);

    private static readonly (OutageKind Kind, Regex Pattern)[] Patterns =
    {
        (OutageKind.Electricity, R(@"\bbrak\s+(pradu|swiatla|zasilania)\b|\bnie\s+ma\s+(pradu|swiatla)\b|\bawari\w*\s+(pradu|zasilania)\b|\bwylaczon\w*\s+prad\b")),
        (OutageKind.Water, R(@"\bbrak\s+wody\b|\bnie\s+ma\s+wody\b|\bawari\w*\s+wod\w*|\bnie\s+leci\s+woda\b")),
        (OutageKind.Heating, R(@"\bbrak\s+(ogrzewania|ciepla)\b|\bnie\s+ma\s+(ogrzewania|ciepla)\b|\bawari\w*\s+ogrzewania\b")),
        (OutageKind.Gas, R(@"\bbrak\s+gazu\b|\bnie\s+ma\s+gazu\b")),
    };

    private static Regex R(string pattern) =>
        new(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static OutageKind? Classify(string? title, string? description)
    {
        var text = TextNormalizer.Normalize($"{title} {description}");
        foreach (var (kind, pattern) in Patterns)
            if (pattern.IsMatch(text)) return kind;
        return null;
    }

    /// <summary>Przyjmuje wyłącznie OTWARTE zgłoszenia (filtrowanie statusu robi wywołujący).</summary>
    public static IReadOnlyList<MassOutage> Detect(IEnumerable<OutageSnapshot> openIncidents)
    {
        var classified = new List<(OutageSnapshot Snapshot, OutageKind Kind, string AddressKey)>();
        foreach (var s in openIncidents)
        {
            var kind = Classify(s.Title, s.Description);
            if (kind is null) continue;
            var key = DuplicateDetector.AddressKey(s.Address);
            if (key.Length == 0) continue;
            classified.Add((s, kind.Value, key));
        }

        var result = new List<MassOutage>();
        foreach (var group in classified.GroupBy(c => (c.Snapshot.EstateId, c.AddressKey, c.Kind)))
        {
            var sorted = group.Select(g => g.Snapshot).OrderBy(s => s.CreatedAt).ToList();
            var members = new HashSet<int>();

            // Okno przesuwne: czy istnieje 24-godzinny przedział z co najmniej MinIncidents zgłoszeniami.
            for (var i = 0; i < sorted.Count; i++)
            {
                var j = i;
                while (j + 1 < sorted.Count && sorted[j + 1].CreatedAt - sorted[i].CreatedAt <= Window) j++;
                if (j - i + 1 >= MinIncidents)
                    for (var k = i; k <= j; k++) members.Add(sorted[k].Id);
            }

            if (members.Count >= MinIncidents)
            {
                var ids = sorted.Where(s => members.Contains(s.Id)).Select(s => s.Id).ToList();
                var address = sorted.First(s => members.Contains(s.Id)).Address;
                result.Add(new MassOutage(group.Key.EstateId, address, group.Key.Kind, ids));
            }
        }
        return result.OrderByDescending(o => o.Count).ToList();
    }
}
