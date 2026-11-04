# Infrastruktura i architektura

## Stos technologiczny
| Warstwa | Wybór |
|---|---|
| Framework | ASP.NET Core 8, Razor Pages |
| Dane | EF Core 8 + SQLite (plik `housing.db`) |
| Uwierzytelnianie | Cookie, role `User` / `Admin`, polityka `AdminOnly` |
| Pliki | Lokalny folder (`Storage:UploadPath`), serwowane przez endpoint `/files/{photoId}` z kontrolą dostępu |
| Frontend | Razor, własny CSS (ciemny motyw), odrobina JS (podgląd priorytetu i duplikatów) |
| Testy | xUnit 2.9, `Microsoft.AspNetCore.Mvc.Testing` |

## Struktura repozytorium
```
HousingManagement/            aplikacja
  Models/                     encje i enumy
  Data/                       AppDbContext, DbSeeder (seed + lekka migracja)
  Services/                   reguły biznesowe i obsługa plików
  Pages/                      Account, Incidents, Admin
  wwwroot/                    CSS, grafiki
HousingManagement.Tests/      Unit/ i Integration/
docs/                         dokumentacja kontekstowa
```

## Konfiguracja (`appsettings.json`, nadpisywalna zmiennymi środowiskowymi)
| Klucz | Znaczenie |
|---|---|
| `ConnectionStrings:Default` | ścieżka bazy SQLite |
| `Storage:UploadPath` | folder zdjęć (lokalny, konfigurowalny) |
| `Storage:MaxFilesPerIncident`, limity rozmiaru | ograniczenia uploadu |
| `Seed:Estates` | lista osiedli tworzona przy pierwszym starcie |
| `Seed:AdminEmail`, `Seed:AdminPassword` | konto administratora (domyślnie `admin@osiedle.local` / `Admin123!`) |

**Przed użyciem produkcyjnym zmień hasło administratora.**

## Baza danych
- Tworzona przez `EnsureCreated`; kolejne zmiany schematu wprowadza ręczna, idempotentna migracja w `DbSeeder` (sprawdza `pragma_table_info`, wykonuje `ALTER TABLE` / `CREATE TABLE IF NOT EXISTS`), dzięki czemu istniejąca baza działa po aktualizacji.
- Kluczowe relacje: Osiedle→Użytkownik/Zgłoszenie (Restrict), Zgłoszenie→Pracownik (SetNull), Zgłoszenie→Zdjęcia/Komentarze (kaskadowo).
- Priorytet efektywny (po awarii zbiorczej) jest liczony w locie, nie jest zapisywany.

## Uruchomienie lokalne
```
dotnet run --project HousingManagement
dotnet test
```
Podgląd danych: rozszerzenie SQLite Viewer w Visual Studio lub DB Browser for SQLite na pliku `housing.db`.

## Środowisko docelowe (propozycja)
- Pojedynczy kontener / usługa App Service z .NET 8, wolumenem na `housing.db` i folder zdjęć (dane muszą być trwałe).
- HTTPS na poziomie hosta, jedna instancja (SQLite nie nadaje się do skalowania poziomego).
- Kopie zapasowe: okresowa kopia pliku bazy i folderu zdjęć.

## CI/CD (plan)
GitHub Actions: `dotnet restore` → `dotnet build` → `dotnet test` przy każdym pushu i pull requeście na `develop` i `main`.

## Bezpieczeństwo operacyjne
- Sekrety (hasło admina) przez zmienne środowiskowe, nie w repozytorium.
- Zdjęcia poza `wwwroot`, dostępne tylko przez autoryzowany endpoint.
- Nazwy zapisanych plików generowane (GUID), walidacja typu i rozmiaru.
