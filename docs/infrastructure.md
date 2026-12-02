# Infrastruktura i architektura – Osiedlomat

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
| `Storage:MaxFilesPerIncident` (5), `Storage:MaxFileSizeMb` (5), `Storage:AllowedExtensions` | ograniczenia uploadu (jpg, jpeg, png, gif, webp) |
| `Seed:UseDemoData` | `true` (domyślnie): przy braku pliku bazy kopiuje `SeedData/housing.demo.db`; `false`: zaczyna od pustej bazy |
| `Seed:Estates` | lista osiedli tworzona przy pustej bazie |
| `Seed:AdminEmail`, `Seed:AdminPassword` | konto administratora (domyślnie `admin@osiedle.local` / `Admin123!`) |

**Przed użyciem produkcyjnym zmień hasło administratora** i ustaw `Seed:UseDemoData` na `false`, bo baza demo zawiera konta testowe z hasłem `Pass`.

Każdy klucz można nadpisać zmienną środowiskową z podwójnym podkreśleniem, np. `ConnectionStrings__Default`, `Storage__UploadPath`, `Seed__UseDemoData`, `Seed__AdminPassword`.

## Baza danych
- Tworzona przez `EnsureCreated`; kolejne zmiany schematu wprowadza ręczna, idempotentna migracja w `DbSeeder` (sprawdza `pragma_table_info`, wykonuje `ALTER TABLE` / `CREATE TABLE IF NOT EXISTS`), dzięki czemu istniejąca baza działa po aktualizacji.
- Kluczowe relacje: Osiedle→Użytkownik/Zgłoszenie (Restrict), Zgłoszenie→Pracownik (SetNull), Zgłoszenie→Zdjęcia/Komentarze (kaskadowo).
- Priorytet efektywny (po awarii zbiorczej) jest liczony w locie, nie jest zapisywany.

## Dane demonstracyjne
- Plik `HousingManagement/SeedData/housing.demo.db` jest w repozytorium (kopiowany także do katalogu wyjściowego i publikacji). Zawiera 3 osiedla, 7 pracowników, 8 kont (hasło `Pass`, administrator `Admin123!`) i 19 zgłoszeń o różnych priorytetach i statusach, w tym awarię zbiorczą i zgłoszenia po terminie.
- Żywy plik `App_Data/housing.db` jest w `.gitignore`, bo aplikacja zmienia go przy każdym uruchomieniu (tryb WAL). Daty w bazie demo są stałe, więc z czasem coraz więcej zgłoszeń jest po terminie.
- Testy integracyjne wyłączają dane demo (`Seed__UseDemoData=false`) i startują z pustej bazy.

## Uruchomienie lokalne
```
dotnet run --project HousingManagement
dotnet test
```
Domyślny adres z `launchSettings.json`: `https://localhost:52072` (HTTP: `52073`).

Podgląd danych: rozszerzenie SQLite Viewer w Visual Studio lub DB Browser for SQLite na pliku `housing.db`. Przed ręczną edycją pliku zatrzymaj aplikację (pliki `-wal` i `-shm` oznaczają otwarte połączenie).

## Środowisko docelowe (propozycja, jeszcze niewdrożone)
Wymóg nadrzędny: **trwały dysk** na plik bazy i zdjęcia oraz **jedna instancja** (SQLite nie skaluje się poziomo).

| Opcja | Szacowany koszt | Ocena |
|---|---|---|
| Azure App Service F1 | 0 USD | demo: 60 min CPU dziennie, brak SLA, nie do produkcji |
| Azure App Service B1 (Linux) | ok. 13 USD miesięcznie | rekomendowane na stałe, dysk `/home` trwały |
| Azure Container Apps | ok. 4–10 USD miesięcznie | wymaga Dockerfile, rejestru i dysku Azure Files |
| Fly.io | ok. 2 USD miesięcznie (maszyna) + wolumen | trwały wolumen, wymaga karty |
| Cloudflare Containers | od 5 USD miesięcznie | dysk najpewniej efemeryczny, wymagałby przeniesienia danych do D1/R2 |
| Render (darmowy), Google Cloud Run | 0 USD | odpadają: brak trwałego dysku |

Ceny orientacyjne (stan na listopad 2026, część z zestawień zewnętrznych) i wymagają weryfikacji w kalkulatorze dostawcy.

Zmiany potrzebne przed wdrożeniem:
1. Dane poza folderem wdrożenia: `ConnectionStrings__Default` i `Storage__UploadPath` na trwały katalog (na App Service pod `/home/...`), inaczej kolejne wdrożenie może je skasować.
2. SQLite na dysku sieciowym (`/home`, Azure Files): tryb WAL bywa tam zawodny, więc ustawić `PRAGMA journal_mode=DELETE` albo przejść na Azure SQL.
3. HTTPS na poziomie hosta, zmiana hasła administratora, `Seed__UseDemoData=false` na produkcji.
4. Kopie zapasowe: okresowa kopia pliku bazy i folderu zdjęć.

## CI/CD (plan, jeszcze niezrobione)
Folder `.github/workflows` jest na razie pusty. Planowany workflow GitHub Actions: `dotnet restore` → `dotnet build` → `dotnet test` przy każdym pushu i pull requeście na `develop` i `main`; w kolejnym kroku opcjonalne wdrożenie na wybrany hosting.

## Bezpieczeństwo operacyjne
- Sekrety (hasło admina) przez zmienne środowiskowe, nie w repozytorium.
- Zdjęcia poza `wwwroot`, dostępne tylko przez autoryzowany endpoint.
- Nazwy zapisanych plików generowane (GUID), walidacja typu i rozmiaru.
