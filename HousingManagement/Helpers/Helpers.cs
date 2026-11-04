using System.Security.Claims;
using HousingManagement.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace HousingManagement.Helpers;

public static class ClaimsExtensions
{
    public static int GetId(this ClaimsPrincipal u) =>
        int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    public static int GetEstateId(this ClaimsPrincipal u) =>
        int.Parse(u.FindFirstValue("EstateId") ?? "0");
}

public static class StatusExtensions
{
    public static string ToPl(this IncidentStatus s) => s switch
    {
        IncidentStatus.Created => "Utworzono zgłoszenie",
        IncidentStatus.InProgress => "Przetwarzanie zgłoszenia",
        IncidentStatus.Cancelled => "Anulowane",
        IncidentStatus.Resolved => "Rozwiązane",
        _ => s.ToString()
    };

    public static string Css(this IncidentStatus s) => s switch
    {
        IncidentStatus.Created => "st-created",
        IncidentStatus.InProgress => "st-progress",
        IncidentStatus.Cancelled => "st-cancelled",
        IncidentStatus.Resolved => "st-resolved",
        _ => ""
    };
}

public static class PriorityExtensions
{
    public static string ToPl(this IncidentPriority p) => p switch
    {
        IncidentPriority.Low => "Niski",
        IncidentPriority.Normal => "Normalny",
        IncidentPriority.High => "Wysoki",
        IncidentPriority.Critical => "Krytyczny",
        _ => p.ToString()
    };

    public static string Css(this IncidentPriority p) => p switch
    {
        IncidentPriority.Low => "pr-low",
        IncidentPriority.Normal => "pr-normal",
        IncidentPriority.High => "pr-high",
        IncidentPriority.Critical => "pr-critical",
        _ => ""
    };
}

public static class AuthHelper
{
    public static async Task SignInUserAsync(HttpContext ctx, User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("EstateId", user.EstateId.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });
    }
}
