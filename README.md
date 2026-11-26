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

## Docker (wdrożenie na serwerze)
Wymagany Docker z pluginem Compose. Dane (baza, zdjęcia, klucze sesji) są na wolumenie `osiedlomat-data`, więc przetrwają aktualizacje kontenera.
```
cp .env.example .env          # uzupełnij ADMIN_PASSWORD
docker compose up -d --build  # aplikacja pod http://SERWER:8080
```
- **HTTPS:** ustaw `DOMAIN` w `.env`, `HTTP_BIND=127.0.0.1`, skieruj DNS na serwer, otwórz porty 80 i 443 i uruchom `docker compose --profile https up -d --build` (Caddy sam pobierze certyfikat).
- **Aktualizacja:** `git pull && docker compose up -d --build` (dane zostają).
- **Kopia zapasowa:** `docker run --rm -v osiedlomat_osiedlomat-data:/data -v "$PWD":/backup alpine tar czf /backup/osiedlomat-data.tgz -C /data .` (nazwa wolumenu ma prefiks katalogu projektu; sprawdź `docker volume ls`).
- Pierwsze logowanie: `ADMIN_EMAIL` i `ADMIN_PASSWORD` z `.env`. `SEED_DEMO_DATA=true` ładuje konta demo (hasło `Pass`), nie używaj tego na produkcji.
