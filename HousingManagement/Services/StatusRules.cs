using HousingManagement.Models;

namespace HousingManagement.Services;

/// <summary>
/// Reguła biznesowa: zmiana statusu na „Anulowane” lub „Rozwiązane” wymaga komentarza administratora
/// (uzasadnienia dla mieszkańców). Pozostałe statusy nie wymagają komentarza.
/// </summary>
public static class StatusRules
{
    public const int MaxCommentLength = 2000;

    public static bool RequiresComment(IncidentStatus status) =>
        status == IncidentStatus.Cancelled || status == IncidentStatus.Resolved;

    /// <summary>Zwraca komunikat błędu albo null, gdy zmiana statusu jest dozwolona.</summary>
    public static string? Validate(IncidentStatus current, IncidentStatus next, string? comment)
    {
        var text = comment?.Trim();
        if (!string.IsNullOrEmpty(text) && text.Length > MaxCommentLength)
            return $"Komentarz może mieć maksymalnie {MaxCommentLength} znaków.";

        if (next != current && RequiresComment(next) && string.IsNullOrEmpty(text))
            return "Zmiana statusu na „Anulowane” lub „Rozwiązane” wymaga dodania komentarza.";

        return null;
    }
}
