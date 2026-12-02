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

public enum WorkerSpecialty
{
    General = 0,     // Ogólny
    Plumber = 1,     // Hydraulik
    Electrician = 2, // Elektryk
    Gas = 3,         // Gazownik
    Elevator = 4,    // Technik wind
    Grounds = 5      // Teren i porządek
}

public enum OutageKind
{
    Electricity = 0, // brak prądu
    Water = 1,       // brak wody
    Heating = 2,     // brak ogrzewania
    Gas = 3          // brak gazu
}

public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";
}
