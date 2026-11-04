namespace HousingManagement.Models;

public enum IncidentStatus
{
    Created = 0,     // Utworzono zgłoszenie
    InProgress = 1,  // Przetwarzanie zgłoszenia
    Cancelled = 2,   // Anulowane
    Resolved = 3     // Rozwiązane
}

public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";
}
