using System.Text.RegularExpressions;
using HousingManagement.Models;

namespace HousingManagement.Services;

public record PrioritySuggestion(IncidentPriority Priority, IReadOnlyList<string> Reasons);

/// <summary>
/// Reguła biznesowa: automatyczna sugestia priorytetu zgłoszenia na podstawie tytułu i opisu.
/// Wygrywa najwyższy priorytet ze znalezionych słów kluczowych:
/// Krytyczny (zagrożenie życia/mienia) &gt; Wysoki (awarie, usterki wpływające na mieszkańców)
/// &gt; Niski (estetyka, porządek) &gt; Normalny (brak dopasowania).
/// </summary>
public static class IncidentPriorityRules
{
    // Wzorce działają na tekście znormalizowanym (bez polskich znaków), od początku słowa.
    private static readonly (Regex Pattern, IncidentPriority Priority)[] Rules =
    {
        // --- Krytyczny ---
        (R(@"\bpozar\w*"), IncidentPriority.Critical),
        (R(@"\bdym\b|\bdymi\w*|\bzadymion\w*"), IncidentPriority.Critical),
        (R(@"\bgaz(u|ie|em|owy|owa|owe|owych)?\b|\bulatnia\w*|\bulatnie\w*"), IncidentPriority.Critical),
        (R(@"\bwybuch\w*"), IncidentPriority.Critical),
        (R(@"\bzwarci\w*|\biskr\w*|\bporaz\w*|\bpod napieciem\b"), IncidentPriority.Critical),
        (R(@"\bzalani\w*|\bzalew\w*|\bzalan\w*|\bpotop\w*"), IncidentPriority.Critical),
        (R(@"\bpek(l|ni)\w*\s+(rur|przewod|instalacj)\w*"), IncidentPriority.Critical),
        (R(@"\buwiezion\w*|\bzagrozeni\w*\s+zycia|\bzawal\w*"), IncidentPriority.Critical),

        // --- Wysoki ---
        (R(@"\bbrak\s+(pradu|wody|ogrzewania|ciepla|swiatla|gazu)\b"), IncidentPriority.High),
        (R(@"\bwind\w*"), IncidentPriority.High),
        (R(@"\bprzeciek\w*|\bcieknie\b|\bciekn\w*|\bwyciek\w*"), IncidentPriority.High),
        (R(@"\bwybit\w*\s+szyb\w*|\bwlam\w*|\bkradziez\w*|\bwandal\w*|\bzdewastow\w*"), IncidentPriority.High),
        (R(@"\bdomofon\w*"), IncidentPriority.High),
        (R(@"\bszczur\w*|\bkarale\w*|\bplesn\w*|\bgrzyb\w*"), IncidentPriority.High),
        (R(@"\boblodz\w*|\bslisk\w*|\bniebezpiecz\w*|\bdziur\w*"), IncidentPriority.High),

        // --- Niski ---
        (R(@"\bgraffiti\b|\bbazgro\w*|\bfarb\w*|\bmalowan\w*"), IncidentPriority.Low),
        (R(@"\btrawnik\w*|\bkoszen\w*|\bchwast\w*|\bzywoplot\w*"), IncidentPriority.Low),
        (R(@"\blawk\w*|\bsmieci\w*|\bnieporzad\w*|\bestetyk\w*|\bkosmetyk\w*"), IncidentPriority.Low),
    };

    private static Regex R(string pattern) =>
        new(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Podniesienie priorytetu o jeden stopień (minimum Wysoki) – używane przy awarii zbiorczej.</summary>
    public static IncidentPriority Escalate(IncidentPriority priority) => priority switch
    {
        IncidentPriority.Low or IncidentPriority.Normal => IncidentPriority.High,
        IncidentPriority.High => IncidentPriority.Critical,
        _ => priority
    };

    public static PrioritySuggestion Suggest(string? title, string? description)
    {
        var text = TextNormalizer.Normalize($"{title} {description}");
        var reasons = new List<string>();
        var best = (IncidentPriority?)null;

        foreach (var (pattern, priority) in Rules)
        {
            var m = pattern.Match(text);
            if (!m.Success) continue;
            reasons.Add(m.Value.Trim());
            if (best is null || Rank(priority) > Rank(best.Value)) best = priority;
        }

        return new PrioritySuggestion(best ?? IncidentPriority.Normal, reasons.Distinct().ToList());
    }

    // Niski jest niżej niż Normalny, ale Normalny to tylko brak dopasowania – więc dopasowanie Low go "wygrywa".
    // Dopasowanie Wysoki/Krytyczny zawsze przebija Niski.
    private static int Rank(IncidentPriority p) => p switch
    {
        IncidentPriority.Critical => 3,
        IncidentPriority.High => 2,
        IncidentPriority.Low => 1,
        _ => 0
    };
}
