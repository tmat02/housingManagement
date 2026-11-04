# Roadmapa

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
- [x] Testy jednostkowe i integracyjne (xUnit)
- [x] Dokumentacja kontekstowa (`docs/`)

## Najbliżej
- [ ] Potwierdzone uruchomienie `dotnet test` i poprawki po pierwszym przebiegu
- [ ] CI w GitHub Actions (build + testy)
- [ ] Instrukcja uruchamiania testów w README
- [ ] Wdrożenie pod publicznym adresem (Dockerfile, trwały wolumen)

## Później
- [ ] Powiadomienia e-mail o zmianie statusu i nowych awariach zbiorczych
- [ ] Reset hasła i zmiana hasła przez użytkownika
- [ ] Konfigurowalne limity SLA i słowa kluczowe priorytetów z poziomu panelu
- [ ] Eksport zgłoszeń do CSV
- [ ] Historia zmian zgłoszenia (kto i kiedy zmienił status/priorytet)
- [ ] Przejście z SQLite na PostgreSQL przy większej skali

## Znane ograniczenia
- SQLite: jedna instancja aplikacji.
- Brak powiadomień, brak resetu hasła.
- Priorytet i dopasowanie pracownika opierają się na słowach kluczowych (po polsku), nie na modelu językowym.
