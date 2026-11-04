using System.Text.RegularExpressions;
using HousingManagement.Models;

namespace HousingManagement.Services;

public record WorkerLoad(int Id, string Name, WorkerSpecialty Specialty, int OpenCount);

public record WorkerSuggestion(
    int WorkerId, string Name, WorkerSpecialty Specialty, int OpenCount,
    bool ExactMatch, IReadOnlyList<string> Reasons);

/// <summary>
/// Reguła biznesowa: sugerowanie pracownika dla zgłoszenia.
/// 1) Z treści zgłoszenia ustalana jest potrzebna specjalizacja (np. „przeciek” → hydraulik).
/// 2) Spośród pracowników o tej specjalizacji wybierany jest ten z najmniejszą liczbą otwartych zgłoszeń.
/// 3) Gdy nikt nie pasuje – wybierany jest najmniej obciążony pracownik ogólny, a w ostateczności dowolny.
/// </summary>
public static class WorkerAssignmentRules
{
    // Kolejność = rozstrzyganie remisów (od najważniejszej specjalizacji).
    private static readonly (WorkerSpecialty Specialty, Regex Pattern)[] Rules =
    {
        (WorkerSpecialty.Gas, R(@"\bgaz(u|ie|em|owy|owa|owe)?\b|\bulatnia\w*|\bulatnie\w*")),
        (WorkerSpecialty.Electrician, R(@"\bprad(u|em|owy)?\b|\bzwarci\w*|\biskr\w*|\boswietl\w*|\bzarowk\w*|\bswiatl\w*|\bbezpiecznik\w*|\bgniazd\w*|\bdomofon\w*|\belektry\w*|\bkabel\w*|\bkable\b")),
        (WorkerSpecialty.Plumber, R(@"\bprzeciek\w*|\bciek\w*|\bwyciek\w*|\bzalani\w*|\bzalew\w*|\bzalan\w*|\brur\w*|\bwod(a|y|e|zie)\b|\bkran\w*|\bkanalizac\w*|\bwc\b|\btoalet\w*|\bgrzejnik\w*|\bogrzewani\w*|\bcieplej\b")),
        (WorkerSpecialty.Elevator, R(@"\bwind\w*")),
        (WorkerSpecialty.Grounds, R(@"\btrawnik\w*|\bkoszen\w*|\bchwast\w*|\bzywoplot\w*|\bsmieci\w*|\bsmietnik\w*|\blawk\w*|\bgraffiti\b|\bmalowan\w*|\bsnieg\w*|\boblodz\w*|\bchodnik\w*|\bplac\s+zabaw\b|\bdrzew\w*|\bkrzew\w*")),
    };

    private static Regex R(string pattern) =>
        new(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Ustala potrzebną specjalizację na podstawie liczby dopasowanych słów kluczowych.</summary>
    public static (WorkerSpecialty Specialty, IReadOnlyList<string> Reasons) DetectSpecialty(string? title, string? description)
    {
        var text = TextNormalizer.Normalize($"{title} {description}");
        var best = WorkerSpecialty.General;
        var bestScore = 0;
        IReadOnlyList<string> bestReasons = Array.Empty<string>();

        foreach (var (specialty, pattern) in Rules)
        {
            var words = pattern.Matches(text).Select(m => m.Value.Trim()).Distinct().ToList();
            if (words.Count > bestScore) // ostro większe => przy remisie wygrywa wcześniejsza reguła
            {
                best = specialty;
                bestScore = words.Count;
                bestReasons = words;
            }
        }
        return (best, bestReasons);
    }

    public static WorkerSuggestion? Suggest(string? title, string? description, IEnumerable<WorkerLoad> workers)
    {
        var all = workers.ToList();
        if (all.Count == 0) return null;

        var (specialty, reasons) = DetectSpecialty(title, description);

        var pool = all.Where(w => w.Specialty == specialty).ToList();
        var exact = pool.Count > 0;
        if (!exact) pool = all.Where(w => w.Specialty == WorkerSpecialty.General).ToList();
        if (pool.Count == 0) pool = all;

        var chosen = pool.OrderBy(w => w.OpenCount).ThenBy(w => w.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(w => w.Id).First();
        return new WorkerSuggestion(chosen.Id, chosen.Name, chosen.Specialty, chosen.OpenCount,
            exact && specialty != WorkerSpecialty.General, reasons);
    }
}
