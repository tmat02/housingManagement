using System.Globalization;
using System.Text;

namespace HousingManagement.Services;

/// <summary>Normalizacja tekstu do porównań: małe litery, bez polskich znaków diakrytycznych.</summary>
public static class TextNormalizer
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(ch == 'ł' ? 'l' : ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Rozbija tekst na znormalizowane słowa (litery i cyfry).</summary>
    public static List<string> Tokens(string? text) =>
        System.Text.RegularExpressions.Regex.Split(Normalize(text), "[^a-z0-9]+")
            .Where(t => t.Length > 0).ToList();
}
