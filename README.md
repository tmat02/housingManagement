# Zgłoszenia osiedlowe – zarządzanie incydentami we wspólnocie mieszkaniowej

Aplikacja webowa w **C# / ASP.NET Core 8 (Razor Pages)** z bazą **SQLite** (darmowa, plik lokalny)
i zapisem zdjęć w **lokalnym folderze** konfigurowanym w `appsettings.json`.

## Uruchomienie
```
cd HousingManagement
dotnet run
```
Wymagany .NET SDK 8 (lub nowszy; przy nowszym SDK można zmienić `TargetFramework` w `HousingManagement.csproj`).
Baza i dane początkowe tworzą się automatycznie przy pierwszym uruchomieniu.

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
