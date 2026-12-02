namespace HousingManagement.Services;

public record IncidentSnapshot(int Id, string Title, string Address, string Location);
public record DuplicateMatch(int Id, string Title, double Score);

/// <summary>
/// Reguła biznesowa: wykrywanie możliwych duplikatów zgłoszeń.
/// Zgłoszenie jest podejrzane o duplikat, gdy ma ten sam adres, to samo miejsce (podobne słowa)
/// i podobny tytuł (współczynnik Jaccarda na rdzeniach słów).
/// </summary>
public static class DuplicateDetector
{
    private static readonly HashSet<string> AddressNoise = new()
    {
        "ul", "ulica", "al", "aleja", "os", "osiedle", "pl", "plac", "nr", "bud", "budynek"
    };
    private static readonly HashSet<string> LocationNoise = new() { "na", "w", "we", "przy", "pod", "obok", "i", "z", "p", "pietro" };

    public const double TitleThreshold = 0.34;
    public const double LocationThreshold = 0.5;

    public static IReadOnlyList<DuplicateMatch> Find(IncidentSnapshot candidate, IEnumerable<IncidentSnapshot> existing)
    {
        var addressKey = AddressSet(candidate.Address);
        var locationKey = Stems(candidate.Location, LocationNoise, minLength: 1);
        var titleKey = Stems(candidate.Title, null, minLength: 4);

        var result = new List<DuplicateMatch>();
        foreach (var other in existing)
        {
            if (other.Id == candidate.Id && candidate.Id != 0) continue;
            if (addressKey.Count == 0 || !addressKey.SetEquals(AddressSet(other.Address))) continue;
            if (Jaccard(locationKey, Stems(other.Location, LocationNoise, minLength: 1)) < LocationThreshold) continue;

            var score = Jaccard(titleKey, Stems(other.Title, null, minLength: 4));
            if (score >= TitleThreshold) result.Add(new DuplicateMatch(other.Id, other.Title, Math.Round(score, 2)));
        }
        return result.OrderByDescending(r => r.Score).ToList();
    }

    /// <summary>Klucz budynku: znormalizowany adres bez ozdobników („ul.”, „os.”), niezależny od kolejności słów.</summary>
    public static string AddressKey(string? address) =>
        string.Join(' ', AddressSet(address).OrderBy(t => t, StringComparer.Ordinal));

    private static HashSet<string> AddressSet(string? address) =>
        TextNormalizer.Tokens(address).Where(t => !AddressNoise.Contains(t)).ToHashSet();

    // Rdzeń słowa = pierwsze 5 znaków (odporne na odmianę: "oświetlenie"/"oświetlenia").
    private static HashSet<string> Stems(string? text, HashSet<string>? noise, int minLength) =>
        TextNormalizer.Tokens(text)
            .Where(t => t.Length >= minLength && (noise is null || !noise.Contains(t)))
            .Select(t => t.Length > 5 ? t[..5] : t)
            .ToHashSet();

    private static double Jaccard(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0) return 0;
        var inter = a.Intersect(b).Count();
        var union = a.Count + b.Count - inter;
        return union == 0 ? 0 : (double)inter / union;
    }
}
