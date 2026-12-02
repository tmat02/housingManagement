using System.Net;
using System.Text.RegularExpressions;
using HousingManagement.Data;
using HousingManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HousingManagement.Tests.Integration;

/// <summary>
/// Uruchamia całą aplikację w pamięci (WebApplicationFactory) z osobną, tymczasową bazą SQLite
/// i osobnym folderem na zdjęcia. Jedna instancja jest współdzielona przez wszystkie testy integracyjne.
/// </summary>
public class TestApp : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin.tests@osiedle.local";
    public const string AdminPassword = "AdminTest123!";
    public const string UserPassword = "User1234!";

    private readonly string _tempDir;
    public string UploadDir { get; }

    public TestApp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "housing-tests-" + Guid.NewGuid().ToString("N"));
        UploadDir = Path.Combine(_tempDir, "uploads");
        Directory.CreateDirectory(UploadDir);

        // Konfiguracja przez zmienne środowiskowe – Program.cs odczytuje ją przy starcie.
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={Path.Combine(_tempDir, "test.db")}");
        Environment.SetEnvironmentVariable("Storage__UploadPath", UploadDir);
        Environment.SetEnvironmentVariable("Seed__UseDemoData", "false"); // testy startują z pustej bazy
        Environment.SetEnvironmentVariable("Seed__AdminEmail", AdminEmail);
        Environment.SetEnvironmentVariable("Seed__AdminPassword", AdminPassword);
        Environment.SetEnvironmentVariable("Seed__Estates__0", "Osiedle Testowe A");
        Environment.SetEnvironmentVariable("Seed__Estates__1", "Osiedle Testowe B");
        Environment.SetEnvironmentVariable("Seed__Estates__2", "Osiedle Testowe C");
    }

    // ---------- Klienci HTTP ----------

    private static readonly WebApplicationFactoryClientOptions ClientOptions = new()
    {
        AllowAutoRedirect = false,
        HandleCookies = true,
        BaseAddress = new Uri("https://localhost")
    };

    public HttpClient CreateAnonymousClient() => CreateClient(ClientOptions);

    public record LoginAttempt(HttpClient Client, HttpResponseMessage Response, string Html);

    public async Task<LoginAttempt> TryLoginAsync(string email, string password)
    {
        var client = CreateAnonymousClient();
        var response = await PostFormAsync(client, "/Account/Login", "/Account/Login", new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password
        });
        return new LoginAttempt(client, response, await ReadHtmlAsync(response));
    }

    public async Task<HttpClient> LoginAsync(string email, string password = UserPassword)
    {
        var attempt = await TryLoginAsync(email, password);
        Assert.Equal(HttpStatusCode.Redirect, attempt.Response.StatusCode);
        return attempt.Client;
    }

    public Task<HttpClient> LoginAdminAsync() => LoginAsync(AdminEmail, AdminPassword);

    // ---------- Formularze, antiforgery, HTML ----------

    public async Task<string> GetTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var m = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        if (!m.Success) throw new InvalidOperationException($"Brak tokenu antiforgery na stronie {url}.");
        return m.Groups[1].Value;
    }

    /// <summary>Wysyła formularz POST z poprawnym tokenem antiforgery (pobranym ze strony tokenPage).</summary>
    public async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string tokenPage, string url, IDictionary<string, string>? fields = null)
    {
        var data = new Dictionary<string, string>(fields ?? new Dictionary<string, string>())
        {
            ["__RequestVerificationToken"] = await GetTokenAsync(client, tokenPage)
        };
        return await client.PostAsync(url, new FormUrlEncodedContent(data));
    }

    // Razor koduje polskie znaki w HTML (np. &#x105;), więc przed porównaniem dekodujemy.
    public static async Task<string> ReadHtmlAsync(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    public async Task<string> GetHtmlAsync(HttpClient client, string url) =>
        WebUtility.HtmlDecode(await client.GetStringAsync(url));

    public static Dictionary<string, string> Fields(string query) =>
        string.IsNullOrEmpty(query)
            ? new Dictionary<string, string>()
            : query.Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => p.Length > 1 ? p[1] : "");

    // ---------- Dane testowe (bezpośrednio w bazie) ----------

    private async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await action(db);
    }

    public Task<int> EstateIdAsync(string suffix) =>
        WithDbAsync(async db => (await db.Estates.SingleAsync(e => e.Name == "Osiedle Testowe " + suffix)).Id);

    public Task<int> AdminIdAsync() =>
        WithDbAsync(async db => (await db.Users.SingleAsync(u => u.Email == AdminEmail)).Id);

    public static string UniqueEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@test.pl";
    public static string UniqueText(string prefix) => $"{prefix}{Guid.NewGuid():N}";

    public Task<int> CreateUserAsync(string email, int estateId, bool approved = true, bool blocked = false,
        string role = Roles.User, string password = UserPassword) =>
        WithDbAsync(async db =>
        {
            var hasher = Services.GetRequiredService<IPasswordHasher<User>>();
            var user = new User
            {
                Email = email.ToLowerInvariant(),
                FirstName = "Test",
                LastName = "Użytkownik",
                Address = "ul. Testowa 1",
                Phone = "500100200",
                EstateId = estateId,
                Role = role,
                IsApproved = approved,
                IsBlocked = blocked
            };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return user.Id;
        });

    public Task<int> CreateIncidentAsync(int estateId, int reporterId, string title,
        string description = "Opis testowy", string address = "ul. Testowa 1", string location = "klatka A",
        IncidentStatus status = IncidentStatus.Created, IncidentPriority priority = IncidentPriority.Normal,
        DateTime? createdAt = null, int? workerId = null) =>
        WithDbAsync(async db =>
        {
            var created = createdAt ?? DateTime.UtcNow;
            var incident = new Incident
            {
                Title = title, Description = description, Address = address, Location = location,
                Status = status, Priority = priority, PriorityIsAuto = true,
                CreatedAt = created, UpdatedAt = created,
                EstateId = estateId, ReporterId = reporterId, WorkerId = workerId
            };
            db.Incidents.Add(incident);
            await db.SaveChangesAsync();
            return incident.Id;
        });

    /// <summary>Tworzy zdjęcie zgłoszenia (rekord w bazie + plik w folderze na zdjęcia).</summary>
    public Task<int> CreatePhotoAsync(int incidentId) =>
        WithDbAsync(async db =>
        {
            var stored = $"{Guid.NewGuid():N}.png";
            // 1x1 px PNG
            var png = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
            await File.WriteAllBytesAsync(Path.Combine(UploadDir, stored), png);

            var photo = new IncidentPhoto { IncidentId = incidentId, StoredFileName = stored, OriginalFileName = "test.png" };
            db.IncidentPhotos.Add(photo);
            await db.SaveChangesAsync();
            return photo.Id;
        });

    public Task<int> CreateWorkerAsync(string firstName, string lastName, WorkerSpecialty specialty) =>
        WithDbAsync(async db =>
        {
            var w = new Worker { FirstName = firstName, LastName = lastName, Specialization = specialty };
            db.Workers.Add(w);
            await db.SaveChangesAsync();
            return w.Id;
        });

    /// <summary>Usuwa wszystkich pracowników (testy sugestii zależą od ich liczby i obciążenia).</summary>
    public Task<bool> ResetWorkersAsync() =>
        WithDbAsync(async db =>
        {
            foreach (var i in await db.Incidents.Where(i => i.WorkerId != null).ToListAsync()) i.WorkerId = null;
            db.Workers.RemoveRange(await db.Workers.ToListAsync());
            await db.SaveChangesAsync();
            return true;
        });

    public Task<bool> SetBlockedAsync(int userId, bool blocked) =>
        WithDbAsync(async db =>
        {
            (await db.Users.SingleAsync(u => u.Id == userId)).IsBlocked = blocked;
            await db.SaveChangesAsync();
            return true;
        });

    public Task<Incident?> GetIncidentAsync(int id) =>
        WithDbAsync(db => db.Incidents.AsNoTracking().Include(i => i.Comments).FirstOrDefaultAsync(i => i.Id == id));

    public Task<User?> FindUserAsync(string email) =>
        WithDbAsync(db => db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant()));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        try
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {
            // sprzątanie tymczasowych plików nie może wywracać testów
        }
    }
}

[CollectionDefinition("Integration")]
public class IntegrationCollection : ICollectionFixture<TestApp>
{
}
