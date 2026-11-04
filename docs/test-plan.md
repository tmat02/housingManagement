# Plan testów

## Podejście
- **Jednostkowe** (`HousingManagement.Tests/Unit`): czyste reguły biznesowe bez bazy i HTTP – szybkie, deterministyczne.
- **Integracyjne** (`HousingManagement.Tests/Integration`): cała aplikacja w pamięci (`WebApplicationFactory`), tymczasowa baza SQLite i folder zdjęć, realne żądania HTTP z ciasteczkami i tokenem antiforgery.
- Uruchomienie: `dotnet test` lub Test Explorer w Visual Studio.

## Rejestr ryzyk i pokrycie
| # | Ryzyko | Skutek | Testy |
|---|---|---|---|
| R1 | Użytkownik widzi lub otwiera zgłoszenia/zdjęcia innego osiedla | wyciek danych mieszkańców | `AccessControlTests`: tylko własne osiedle, `?EstateIds=` nie rozszerza widoku, Details cudzego → 404, zdjęcie z innego osiedla → odmowa |
| R2 | Zwykły użytkownik wykonuje akcje admina (status, priorytet, przypisanie, komentarz, usunięcie, strony `/Admin`) | manipulacja zgłoszeniami | `AccessControlTests`: wszystkie handlery i strony admina → AccessDenied, stan bazy bez zmian |
| R3 | Ominięcie akceptacji konta / eskalacja roli przy rejestracji | nieuprawniony dostęp, konto admina | `AccessControlTests`: nieaprobowane i zablokowane nie logują się, rejestracja z podmienioną rolą tworzy zwykłe nieaprobowane konto |
| R4 | Zablokowany użytkownik zachowuje aktywną sesję | dalszy dostęp po blokadzie | `AccessControlTests`: blokada kończy sesję |
| R5 | Zablokowanie/usunięcie administratora | utrata dostępu do systemu | `AccessControlTests`: 400, konto nietknięte |
| R6 | Zamknięcie zgłoszenia bez uzasadnienia | brak śladu decyzji | `StatusRulesTests`, `IncidentWorkflowTests`: puste i białe znaki odrzucone, z komentarzem zapisane |
| R7 | Błędny priorytet (np. gaz jako niski) | opóźniona reakcja na zagrożenie | `IncidentPriorityRulesTests`, `IncidentWorkflowTests` |
| R8 | Duplikaty zaśmiecają tablicę lub fałszywe duplikaty z innych osiedli | szum, wyciek informacji | `DuplicateDetectorTests`, test podglądu (tylko to samo osiedle, tylko otwarte) |
| R9 | Błędne liczenie terminów SLA | ukryte przeterminowania | `SlaRulesTests` (granice, zamknięte nie są przeterminowane, priorytet efektywny), `BoardRulesTests` |
| R10 | Zły pracownik przypisany lub awaria przy braku pracowników | błędne zlecenia, wyjątek | `WorkerAssignmentRulesTests`, `IncidentWorkflowTests` |
| R11 | Przeoczona awaria zbiorcza lub fałszywy alarm | brak eskalacji | `MassOutageDetectorTests` (próg 3, okno 24 h, osiedle, adres, rodzaj), `BoardRulesTests` |
| R12 | Brak ochrony antiforgery | CSRF | `IncidentWorkflowTests`: POST bez tokenu → 400 |

## Dane i środowisko testów
- Każdy przebieg ma własny katalog tymczasowy; konfiguracja przez zmienne środowiskowe (`ConnectionStrings__Default`, `Storage__UploadPath`, `Seed__*`).
- Jedna współdzielona instancja aplikacji w kolekcji „Integration” (bez równoległości); testy używają unikalnych tytułów i adresów, by nie zależeć od siebie.
- Odpowiedzi HTML są dekodowane (`HtmlDecode`) przed sprawdzaniem polskich znaków.

## Poza pokryciem (świadomie)
Wygląd (CSS), skrypty JS podglądu, wydajność, przeglądarkowe testy E2E.

## Kryterium wyjścia
Wszystkie testy zielone w `dotnet test` oraz w CI przed scaleniem do `develop`/`main`.
