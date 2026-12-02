# Roadmapa – Osiedlomat

## Zrobione (v1)
- [x] Strona główna, rejestracja z akceptacją admina, logowanie, blokowanie kont
- [x] Tablica zgłoszeń (4 statusy), zdjęcia, komentarze, filtry, wyszukiwarka
- [x] Panel admina: konta (użytkownicy / administratorzy), osiedla, pracownicy, statystyki
- [x] Priorytety automatyczne i ręczne
- [x] Wykrywanie duplikatów przy zgłaszaniu
- [x] SLA i czas pozostały na rozwiązanie
- [x] Sugestia pracownika wg specjalizacji i obciążenia
- [x] Wykrywanie awarii zbiorczych
- [x] Wymóg komentarza przy zamykaniu zgłoszenia
- [x] Nazwa i logo Osiedlomat, rozbudowana strona główna
- [x] Nazwa osiedla użytkownika na tablicy zgłoszeń
- [x] Gotowa baza demo w repozytorium (`SeedData`) i przełącznik `Seed:UseDemoData`
- [x] Testy jednostkowe i integracyjne (xUnit)
- [x] Dokumentacja kontekstowa (`docs/`), aktualizowana wraz ze zmianami

## Najbliżej
- [ ] Potwierdzone uruchomienie `dotnet test` (testy napisane, pierwszy przebieg jeszcze niepotwierdzony) i poprawki po nim
- [ ] CI w GitHub Actions (build + testy); folder `.github/workflows` jest pusty
- [ ] Instrukcja uruchamiania testów w README
- [ ] Commit i push zmian do repozytorium
- [ ] Wdrożenie pod publicznym adresem: rekomendacja App Service B1 (lub F1 na demo), z przeniesieniem danych na trwały dysk i ustawieniem `journal_mode=DELETE` (szczegóły w `infrastructure.md`)

## Terminy certyfikacji (10xDevs)
- Termin 1 (4 listopada 2026) minął.
- Termin 2: 6 grudnia 2026, termin 3 (ostateczny): 10 stycznia 2027, oba do 23:59.
- Zgłoszenie składa się w jednym terminie i niczego nie da się dosłać później.

## Później
- [ ] Powiadomienia e-mail o zmianie statusu i nowych awariach zbiorczych
- [ ] Reset hasła i zmiana hasła przez użytkownika
- [ ] Edycja i usuwanie zgłoszenia przez jego autora (dopóki nie jest przetwarzane)
- [ ] Konfigurowalne limity SLA i słowa kluczowe priorytetów z poziomu panelu
- [ ] Eksport zgłoszeń do CSV
- [ ] Historia zmian zgłoszenia (kto i kiedy zmienił status/priorytet)
- [ ] Przejście z SQLite na PostgreSQL przy większej skali

## Znane ograniczenia
- SQLite: jedna instancja aplikacji.
- Brak powiadomień, brak resetu hasła.
- Priorytet i dopasowanie pracownika opierają się na słowach kluczowych (po polsku), nie na modelu językowym.
