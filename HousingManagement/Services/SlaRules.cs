using HousingManagement.Models;

namespace HousingManagement.Services;

/// <summary>
/// Reguła biznesowa: kontrola terminów reakcji (SLA) zależnych od priorytetu.
/// Krytyczny 4 godziny, Wysoki 2 dni, Normalny 7 dni, Niski 14 dni – liczone od utworzenia zgłoszenia.
/// Zgłoszenie jest „po terminie”, gdy termin minął, a status to nadal Utworzono lub Przetwarzanie.
/// </summary>
public static class SlaRules
{
    public static TimeSpan Limit(IncidentPriority priority) => priority switch
    {
        IncidentPriority.Critical => TimeSpan.FromHours(4),
        IncidentPriority.High => TimeSpan.FromDays(2),
        IncidentPriority.Normal => TimeSpan.FromDays(7),
        IncidentPriority.Low => TimeSpan.FromDays(14),
        _ => TimeSpan.FromDays(7)
    };

    public static bool IsOpen(IncidentStatus status) =>
        status == IncidentStatus.Created || status == IncidentStatus.InProgress;

    public static DateTime Deadline(IncidentPriority priority, DateTime createdAtUtc) =>
        createdAtUtc + Limit(priority);

    public static bool IsOverdue(IncidentPriority priority, IncidentStatus status, DateTime createdAtUtc, DateTime nowUtc) =>
        IsOpen(status) && nowUtc > Deadline(priority, createdAtUtc);

    /// <summary>Wersja dla zgłoszenia – używa priorytetu efektywnego (po ewentualnej awarii zbiorczej).</summary>
    public static bool IsOverdue(Incident incident, DateTime nowUtc) =>
        IsOverdue(incident.EffectivePriority, incident.Status, incident.CreatedAt, nowUtc);

    /// <summary>Czas do terminu (ujemny, jeśli termin minął).</summary>
    public static TimeSpan Remaining(IncidentPriority priority, DateTime createdAtUtc, DateTime nowUtc) =>
        Deadline(priority, createdAtUtc) - nowUtc;

    public static string Format(TimeSpan span)
    {
        var t = span.Duration();
        if (t.TotalDays >= 1) return $"{(int)t.TotalDays} d {t.Hours} h";
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours} h {t.Minutes} min";
        return $"{Math.Max(1, (int)t.TotalMinutes)} min";
    }
}
