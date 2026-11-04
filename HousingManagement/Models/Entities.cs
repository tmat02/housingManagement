using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HousingManagement.Models;

public class Estate
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    public List<User> Users { get; set; } = new();
    public List<Incident> Incidents { get; set; } = new();
}

public class Worker
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string FirstName { get; set; } = "";

    [Required, StringLength(80)]
    public string LastName { get; set; } = "";

    /// <summary>Specjalizacja – używana do sugerowania pracownika dla zgłoszenia.</summary>
    public WorkerSpecialty Specialization { get; set; } = WorkerSpecialty.General;

    public List<Incident> Incidents { get; set; } = new();

    public string FullName => $"{FirstName} {LastName}";
}

public class User
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Email { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    [Required, StringLength(80)]
    public string FirstName { get; set; } = "";

    [Required, StringLength(80)]
    public string LastName { get; set; } = "";

    [Required, StringLength(200)]
    public string Address { get; set; } = "";

    [Required, StringLength(30)]
    public string Phone { get; set; } = "";

    public string Role { get; set; } = Roles.User;
    public bool IsApproved { get; set; }
    public bool IsBlocked { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int EstateId { get; set; }
    public Estate? Estate { get; set; }

    public string FullName => $"{FirstName} {LastName}";
}

public class Incident
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = "";

    [Required, StringLength(4000)]
    public string Description { get; set; } = "";

    /// <summary>Adres, którego dotyczy problem.</summary>
    [Required, StringLength(200)]
    public string Address { get; set; } = "";

    /// <summary>Miejsce występowania problemu (np. klatka B, garaż, plac zabaw).</summary>
    [Required, StringLength(200)]
    public string Location { get; set; } = "";

    public IncidentStatus Status { get; set; } = IncidentStatus.Created;

    /// <summary>Priorytet – domyślnie sugerowany automatycznie na podstawie treści zgłoszenia.</summary>
    public IncidentPriority Priority { get; set; } = IncidentPriority.Normal;

    /// <summary>true = priorytet ustawiony automatycznie, false = zmieniony ręcznie przez administratora.</summary>
    public bool PriorityIsAuto { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int EstateId { get; set; }
    public Estate? Estate { get; set; }

    public int ReporterId { get; set; }
    public User? Reporter { get; set; }

    /// <summary>Pracownik odpowiedzialny za zgłoszenie (przypisuje administrator).</summary>
    public int? WorkerId { get; set; }
    public Worker? Worker { get; set; }

    public List<IncidentPhoto> Photos { get; set; } = new();
    public List<IncidentComment> Comments { get; set; } = new();

    // --- Pola wyliczane (nie zapisywane w bazie) ---

    /// <summary>Priorytet po uwzględnieniu awarii zbiorczej (ustawiany przez OutageService).</summary>
    [NotMapped] public IncidentPriority? EffectivePriorityOverride { get; set; }
    [NotMapped] public IncidentPriority EffectivePriority => EffectivePriorityOverride ?? Priority;

    /// <summary>Czy zgłoszenie należy do wykrytej awarii zbiorczej.</summary>
    [NotMapped] public bool InMassOutage { get; set; }
}

public class IncidentPhoto
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident? Incident { get; set; }

    public string StoredFileName { get; set; } = "";
    public string OriginalFileName { get; set; } = "";
}

public class IncidentComment
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident? Incident { get; set; }

    public int AuthorId { get; set; }
    public User? Author { get; set; }

    [Required, StringLength(2000)]
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
