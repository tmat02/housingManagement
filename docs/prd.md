# PRD – Osiedlomat: system zarządzania incydentami we wspólnocie mieszkaniowej

## 1. Cel i problem
Mieszkańcy zgłaszają usterki (wyciek, brak prądu, awaria windy) telefonem lub mailem. Zarząd traci przegląd sytuacji, zgłoszenia się dublują, a nikt nie pilnuje terminów. Osiedlomat to aplikacja webowa z jednym miejscem do zgłaszania i obsługi incydentów, z priorytetami, terminami reakcji i podziałem na osiedla.

## 2. Użytkownicy i role
| Rola | Możliwości |
|---|---|
| Gość | Strona główna (opis funkcji i kroków działania), logowanie, rejestracja. |
| Użytkownik | Dodaje zgłoszenia (adres, miejsce problemu, zdjęcia), widzi tablicę **tylko swojego osiedla** wraz z nazwą tego osiedla, filtruje zgłoszenia. |
| Administrator | Wszystko, co użytkownik, na wszystkich osiedlach, oraz: zmiana statusów, priorytetów, komentarze, przypisywanie pracowników, usuwanie zgłoszeń, zarządzanie osiedlami, pracownikami i kontami, statystyki. |

## 3. Wymagania funkcjonalne
### 3.1 Konta
- Rejestracja: osiedle (lista), adres, imię, nazwisko, telefon, e-mail, hasło. Powstaje wyłącznie konto zwykłego użytkownika.
- Logowanie możliwe dopiero po akceptacji przez administratora. Konto zablokowane dostaje komunikat o blokadzie.
- Administrator: akceptuje, blokuje/odblokowuje, edytuje i usuwa konta. Kont administratorów nie można blokować ani usuwać. Lista kont jest podzielona na: oczekujące, użytkownicy, administratorzy, zablokowane.

### 3.2 Zgłoszenia
- Pola: tytuł, opis, adres, miejsce problemu, zdjęcia (limit liczby i rozmiaru, folder lokalny konfigurowany w ustawieniach).
- Statusy: *Utworzono zgłoszenie*, *Przetwarzanie zgłoszenia*, *Anulowane*, *Rozwiązane*. Zmienia je tylko administrator.
- Zmiana na *Anulowane* lub *Rozwiązane* wymaga komentarza (max 2000 znaków).
- Tablica w 4 kolumnach (po statusach), wyszukiwarka, filtry „Moje” i „Po terminie”; administrator filtruje po wielu osiedlach.
- Karta zgłoszenia pokazuje priorytet, znacznik „Awaria zbiorcza” i „Po terminie” oraz czas pozostały na rozwiązanie.
- Komentarze administratora, usuwanie zgłoszeń (administrator). Autor zgłoszenia nie edytuje ani nie usuwa go samodzielnie.

### 3.3 Logika biznesowa
1. **Priorytet automatyczny** (Niski / Normalny / Wysoki / Krytyczny) wyliczany z tytułu i opisu (np. gaz, zalanie → krytyczny; graffiti → niski). Administrator może go ręcznie zmienić i wrócić do automatycznego.
2. **Wykrywanie duplikatów** już w formularzu: podobne otwarte zgłoszenia z tego samego osiedla i adresu są podpowiadane przed wysłaniem.
3. **SLA**: limit czasu zależny od priorytetu (Krytyczny 4 h, Wysoki 2 dni, Normalny 7 dni, Niski 14 dni). Zgłoszenie pokazuje czas pozostały lub przekroczony; filtr „Po terminie”.
4. **Sugestia pracownika**: dopasowanie specjalizacji (hydraulik, elektryk, gaz, winda, tereny zielone) do treści zgłoszenia i najmniejsze obciążenie otwartymi zgłoszeniami.
5. **Awaria zbiorcza**: ≥3 otwarte zgłoszenia tego samego rodzaju (prąd, woda, ogrzewanie, gaz) z tego samego adresu w oknie 24 h → oznaczenie „Awaria zbiorcza”, automatyczne podniesienie priorytetu o stopień, baner dla administratora.

### 3.4 Słowniki i statystyki
- Osiedla i pracownicy (imię, nazwisko, specjalizacja) edytowane przez administratora.
- Strona statystyk (administrator): wszystkie i otwarte zgłoszenia, krytyczne otwarte, po terminie, aktywne awarie zbiorcze, rozkład statusów, zestawienie według osiedli, nowe zgłoszenia z ostatnich 30 dni, konta do akceptacji i średni czas rozwiązania.

### 3.5 Strona główna i marka
- Nazwa aplikacji: **Osiedlomat**, z logo i ikoną karty przeglądarki.
- Strona główna przedstawia funkcje (zgłaszanie, tablica, priorytety, terminy, duplikaty, awarie zbiorcze, przydział pracowników, komentarze, konta), cztery kroki działania oraz podział na mieszkańców i administrację.

## 4. Wymagania niefunkcjonalne
- **Bezpieczeństwo**: uwierzytelnianie cookie, role, hasła hashowane (`IPasswordHasher`), ochrona antiforgery na każdym POST, izolacja danych między osiedlami (także dla zdjęć), sprawdzanie `IsApproved`/`IsBlocked` przy każdym żądaniu (blokada kończy aktywną sesję).
- **Prostota wdrożenia**: SQLite, brak zewnętrznych usług, konfiguracja w `appsettings.json`.
- **Wygląd**: stały ciemny motyw z tłem osiedla, układ dostosowany do węższych ekranów (media queries w `site.css`).
- **Dane demonstracyjne**: gotowa baza (`SeedData/housing.demo.db`) kopiowana przy pierwszym uruchomieniu, dzięki czemu każdy widzi te same konta, pracowników i zgłoszenia (patrz `infrastructure.md`).
- **Testowalność**: reguły biznesowe w czystych klasach (`Services/`), testy jednostkowe i integracyjne.

## 5. Poza zakresem (v1)
Powiadomienia e-mail/SMS, reset i zmiana hasła przez użytkownika, edycja i usuwanie zgłoszenia przez jego autora, aplikacja mobilna, integracje z systemami zewnętrznymi, wielojęzyczność, skalowanie na wiele instancji.

## 6. Kryteria akceptacji (skrót)
- Użytkownik nie zobaczy i nie otworzy zgłoszenia ani zdjęcia z innego osiedla.
- Zwykły użytkownik nie wykona żadnej akcji administratora.
- Zgłoszenia nie da się zamknąć bez komentarza.
- Użytkownik na tablicy widzi nazwę swojego osiedla.
- Trzy zgłoszenia „brak prądu” z jednego adresu tworzą awarię zbiorczą i podnoszą priorytet.
