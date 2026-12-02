using System.Security.Claims;
using HousingManagement.Data;
using HousingManagement.Helpers;
using HousingManagement.Models;
using HousingManagement.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Baza danych: SQLite (darmowa, plik lokalny) ---
var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=App_Data/housing.db";
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));

// Dane demonstracyjne: przy pierwszym uruchomieniu (brak pliku bazy) kopiujemy gotową bazę z SeedData,
// dzięki czemu każdy po sklonowaniu repozytorium widzi te same konta, pracowników i zgłoszenia.
if (builder.Configuration.GetValue("Seed:UseDemoData", false))
{
    var dbFile = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connectionString).DataSource;
    var demoFile = Path.Combine(builder.Environment.ContentRootPath, "SeedData", "housing.demo.db");
    if (!string.IsNullOrWhiteSpace(dbFile) && !File.Exists(dbFile) && File.Exists(demoFile))
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbFile))!);
        File.Copy(demoFile, dbFile);
    }
}
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));

// --- Klucze ochrony danych (ciasteczka, tokeny antiforgery): w kontenerze trzeba je trzymać na trwałym wolumenie,
// inaczej po odtworzeniu kontenera wszyscy zostaliby wylogowani. Ustaw DataProtection:KeysPath, aby je zapisać w katalogu.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath)).SetApplicationName("Osiedlomat");

// --- Pliki: lokalny folder konfigurowalny w appsettings.json (sekcja "Storage") ---
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<OutageService>();

// --- Uwierzytelnianie cookie + role ---
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.Cookie.HttpOnly = true;
        o.Cookie.Name = "HousingMgmt.Auth";
        o.SlidingExpiration = true;
        // Wyloguj, jeśli konto zostało usunięte lub zablokowane przez administratora
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var idText = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var ok = int.TryParse(idText, out var id) && await db.Users.AnyAsync(u => u.Id == id && u.IsApproved && !u.IsBlocked);
            if (!ok)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization(o => o.AddPolicy("AdminOnly", p => p.RequireRole(Roles.Admin)));

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/Incidents");
    o.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
});

var app = builder.Build();

await DbSeeder.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Pobieranie zdjęć – tylko dla zalogowanych, z kontrolą dostępu do osiedla zgłoszenia.
app.MapGet("/files/{photoId:int}", [Authorize] async (int photoId, ClaimsPrincipal user, AppDbContext db, IFileStorage storage, HttpContext http) =>
{
    var photo = await db.IncidentPhotos.Include(p => p.Incident).FirstOrDefaultAsync(p => p.Id == photoId);
    if (photo?.Incident is null) return Results.NotFound();
    if (!user.IsInRole(Roles.Admin) && photo.Incident.EstateId != user.GetEstateId()) return Results.Forbid();

    var stream = storage.Open(photo.StoredFileName);
    if (stream is null) return Results.NotFound();

    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return Results.File(stream, storage.GetContentType(photo.StoredFileName));
});

app.MapRazorPages();
app.Run();

// Potrzebne projektowi testowemu (WebApplicationFactory<Program>).
public partial class Program { }
