namespace HousingManagement.Models;

public enum IncidentStatus
{
    Created = 0,     // Utworzono zgłoszenie
    InProgress = 1,  // Przetwarzanie zgłoszenia
    Cancelled = 2,   // Anulowane
    Resolved = 3     // Rozwiązane
}

public enum IncidentPriority
{
    Low = 0,       // Niski
    Normal = 1,    // Normalny
    High = 2,      // Wysoki
    Critical = 3   // Krytyczny
}

public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";
}
