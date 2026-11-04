# Osiedlomat – zarządzanie incydentami we wspólnocie mieszkaniowej

Aplikacja webowa w **C# / ASP.NET Core 8 (Razor Pages)** z bazą **SQLite** (darmowa, plik lokalny)
i zapisem zdjęć w **lokalnym folderze** konfigurowanym w `appsettings.json`.

## Uruchomienie
```
cd HousingManagement
dotnet run
```
Wymagany .NET SDK 8 (lub nowszy; przy nowszym SDK można zmienić `TargetFramework` w `HousingManagement.csproj`).
Baza i dane początkowe tworzą się automatycznie przy pierwszym uruchomieniu.

### Dane demonstracyjne
Przy pierwszym uruchomieniu (gdy nie ma jeszcze pliku `App_Data/housing.db`) aplikacja kopiuje gotową bazę
z `HousingManagement/SeedData/housing.demo.db`. Dzięki temu każdy widzi te same dane: 3 osiedla, 7 pracowników,
8 kont użytkowników, 19 zgłoszeń o różnych priorytetach i statusach (w tym awaria zbiorcza i zgłoszenia po terminie).

| Konto | Hasło |
|---|---|
| `admin@osiedle.local` (administrator) | `Admin123!` |
| `jan.kowalski@example.com`, `anna.nowak@example.com` (Słoneczne) | `Pass` |
| `maria.wisniewska@example.com`, `tomasz.zielinski@example.com` (Zielone) | `Pass` |
| `katarzyna.wojcik@example.com`, `pawel.kaminski@example.com` (Parkowe) | `Pass` |
| `piotr.mazur@example.com` (czeka na akceptację), `robert.szymanski@example.com` (zablokowany) | `Pass` |

Aby zacząć od pustej bazy, ustaw `Seed:UseDemoData` na `false` w `appsettings.json` albo usuń `App_Data/housing.db`
(przy `true` plik zostanie odtworzony z danych demonstracyjnych). Daty zgłoszeń w bazie demo są stałe, więc z czasem
coraz więcej z nich będzie „po terminie”. Plik `App_Data/housing.db` nie jest w repozytorium (`.gitignore`).

**Domyślne konto administratora** (zmień w `appsettings.json`, sekcja `Seed`, PRZED pierwszym uruchomieniem):
`admin@osiedle.local` / `Admin123!`

## Konfiguracja (`HousingManagement/appsettings.json`)
| Klucz | Opis |
|---|---|
| `ConnectionStrings:Default` | Ścieżka do pliku SQLite (domyślnie `App_Data/housing.db`) |
| `Storage:UploadPath` | Folder na zdjęcia – względny (do katalogu aplikacji) lub bezwzględny, np. `C:\\HousingFiles` |
| `Storage:MaxFileSizeMb`, `MaxFilesPerIncident`, `AllowedExtensions` | Limity i dozwolone formaty zdjęć |
| `Seed:*` | Konto administratora i lista osiedli tworzone przy pustej bazie |

## Funkcje
- **Strona główna** – opis portalu, logowanie i rejestracja.
- **Rejestracja** – wybór osiedla (lista), imię, nazwisko, adres, telefon, e-mail, hasło. Tworzy wyłącznie zwykłe konto; **logowanie możliwe dopiero po akceptacji administratora**.
- **Tablica zgłoszeń** – widok kolumnowy według statusów (Utworzono zgłoszenie / Przetwarzanie zgłoszenia / Rozwiązane / Anulowane), wyszukiwanie, filtr „tylko moje”. Użytkownik widzi zgłoszenia swojego osiedla.
- **Nowe zgłoszenie** – tytuł, opis, adres, miejsce wystąpienia, zdjęcia.
- **Administrator** – zmiana statusu, komentarze, usuwanie zgłoszeń; akceptacja/blokowanie/usuwanie użytkowników; dodawanie, zmiana nazwy i usuwanie osiedli; strona statystyk.

## Uwagi
- Schemat bazy tworzony przez `EnsureCreated()` (bez migracji EF). Po zmianie modelu usuń `App_Data/housing.db` albo dodaj migracje.
- Zdjęcia nie są publiczne – serwowane przez `/files/{id}` tylko zalogowanym użytkownikom z tego samego osiedla (i administratorom).
- Przed wdrożeniem produkcyjnym zmień hasło admina i włącz HTTPS.
