# Testy wydajnościowe (C#)

Testy sprawdzają, czy aplikacja obsługuje **50 równocześnie działających użytkowników** w akceptowalnym czasie.
Są w projekcie `SauceDemo.UiTests`, ale nie uruchamiają się przy zwykłym `dotnet test`.

## Co dokładnie jest mierzone

Każdy wirtualny użytkownik to osobny kontekst prawdziwej przeglądarki Chromium (bez okna), który klika po aplikacji
przez te same Page Objecty co testy funkcjonalne. Krok kończy się dopiero, gdy strona jest naprawdę gotowa
(asercje z ponawianiem), więc czasy odpowiadają temu, co widzi użytkownik.

> **Ważne dla interpretacji wyników.** Sauce Demo nie ma backendu: logowanie, koszyk i zamówienie działają
> w JavaScripcie przeglądarki i localStorage. Serwer wysyła tylko pliki statyczne (HTML, JS, CSS, obrazki).
> Pod obciążeniem zmienia się więc praktycznie tylko czas ładowania strony z serwera; kroki wewnątrz aplikacji
> zależą głównie od mocy komputera, na którym działa test. Przy aplikacji z prawdziwym API te same testy
> pokażą także opóźnienia backendu.

Zbierane dane:

| Dane | Źródło |
|---|---|
| Czas każdego kroku scenariusza | stoper wokół akcji Page Objectu (bez czasu namysłu) |
| Czas całego scenariusza | suma kroków udanego przebiegu |
| TTFB, DOMContentLoaded, Load | Navigation Timing API przeglądarki, przy wejściu na stronę startową |
| Liczba żądań i błędów HTTP | zdarzenia `Request` / `Response` / `RequestFailed`; tylko adresy testowanej aplikacji |
| Przepustowość | udane przebiegi na minutę |

## Scenariusze

| Test | Opis |
|---|---|
| `ConcurrentUsers_CompletePurchaseJourney_WithinThresholds` | Najpierw **punkt odniesienia**: 1 użytkownik, 3 przebiegi. Potem **obciążenie**: 50 użytkowników startujących równomiernie w ciągu 10 s, każdy przechodzi pełną ścieżkę zakupu. Raport porównuje medianę każdego kroku z wynikiem pojedynczego użytkownika (kolumna „Spowolnienie p50”). |
| `ConcurrentUsers_SpikeOnLoginPage_WithinThresholds` | **Nagły skok ruchu**: 50 użytkowników wchodzi na stronę startową w tej samej chwili (bez ramp-up). |

Kroki ścieżki zakupu:

| Krok | Co obejmuje |
|---|---|
| `01 Open login page` | pełne załadowanie aplikacji z serwera |
| `02 Log in` | logowanie i wyświetlenie 6 produktów |
| `03 Add 2 products to cart` | dodanie Backpack i Bike Light, licznik koszyka = 2 |
| `04 Open cart` | przejście do koszyka |
| `05 Start checkout` | formularz danych |
| `06 Submit checkout information` | wypełnienie i przejście do podsumowania |
| `07 Finish order` | złożenie zamówienia, komunikat „Thank you for your order!” |
| `08 Log out` | menu → Logout; obejmuje animację wysuwania menu (ok. 0,9 s także dla 1 użytkownika) |

Każdy przebieg zaczyna się w nowym, czystym kontekście, czyli jak nowy użytkownik bez cache i sesji.
Gdy krok się nie uda, przebieg jest przerywany i liczony jako błąd, a pozostali użytkownicy działają dalej.

## Uruchamianie

```bash
cd SauceDemo.UiTests
dotnet test --filter "Category=performance" --logger "console;verbosity=normal"
```

`--logger "console;verbosity=normal"` pokazuje w konsoli postęp i tabelę wyników. Bez niego widać tylko wynik testu.
W VS Code: zadanie **`test: performance (50 użytkowników)`**.

Jeden scenariusz:
```bash
dotnet test --filter "Name=ConcurrentUsers_SpikeOnLoginPage_WithinThresholds" --logger "console;verbosity=normal"
```

Testy mają `[Explicit]`, więc `dotnet test` bez filtra ich nie uruchamia, oraz `[NonParallelizable]`,
więc nie działają równocześnie z testami funkcjonalnymi, które zaburzyłyby pomiar.
Przeglądarki są zawsze bez okna, niezależnie od `.runsettings`.

### Tryb pokazowy (widoczne okna)

Do podglądu, co robią wirtualni użytkownicy. W VS Code: zadanie **`test: performance - pokaz w Chrome (5 widocznych okien)`**.
Z wiersza poleceń (PowerShell):

```powershell
$env:TEST_Performance__Headed = "true"; $env:TEST_Performance__SlowMoMs = "300"
$env:TEST_Performance__BrowserChannel = "chrome"; $env:TEST_Performance__VirtualUsers = "5"
$env:TEST_Performance__BrowserInstances = "5"
dotnet test --filter "Name=ConcurrentUsers_CompletePurchaseJourney_WithinThresholds" --logger "console;verbosity=normal"
```

- `BrowserInstances` = `VirtualUsers` daje każdemu użytkownikowi osobne okno. Przy mniejszej liczbie procesów
  użytkownicy jednego procesu dostają kolejne okna tej samej przeglądarki.
- Używany jest Chrome zainstalowany w systemie, ale z **tymczasowym, czystym profilem**, czyli bez Twoich zakładek,
  haseł i sesji. `"msedge"` uruchamia Edge.
- W trybie pokazowym **progi czasowe nie są oceniane**, bo rysowanie okien i spowolnienie zawyżają czasy.
  Test sprawdza tylko błędy, a raport ma na początku ostrzeżenie „Tryb pokazowy”.
- Pokaz z 50 oknami jest możliwy (`VirtualUsers=50`), ale okna nakładają się na siebie i mocno obciążają komputer.

Zmienne ustawione w PowerShell zostają do zamknięcia terminala. Przed pomiarem usuń je:
`Remove-Item Env:TEST_Performance__*`.

## Konfiguracja (`appsettings.json`, sekcja `Performance`)

| Klucz | Domyślnie | Znaczenie |
|---|---|---|
| `VirtualUsers` | `50` | liczba równoczesnych użytkowników |
| `IterationsPerUser` | `1` | ile razy każdy użytkownik przechodzi scenariusz (więcej próbek = stabilniejsze p95) |
| `RampUpSeconds` | `10` | w jakim czasie startują kolejni użytkownicy (tylko ścieżka zakupu) |
| `ThinkTimeMs` | `500` | przerwa między krokami (czas namysłu); nie wlicza się do czasów kroków |
| `BrowserInstances` | `5` | liczba procesów Chromium, między które rozkładani są użytkownicy |
| `BaselineIterations` | `3` | przebiegi pojedynczego użytkownika przed obciążeniem |
| `ActionTimeoutMs` | `30000` | timeout akcji i nawigacji; dłuższy krok to błąd |
| `MaxErrorRatePercent` | `1` | próg: % nieudanych przebiegów oraz % błędów HTTP |
| `StepP95ThresholdMs` | `3000` | próg: p95 każdego kroku |
| `PageLoadP95ThresholdMs` | `5000` | próg: p95 pełnego załadowania strony (`load`) |
| `Headed` | `false` | tryb pokazowy: widoczne okna przeglądarek |
| `SlowMoMs` | `0` | spowolnienie każdej akcji (> 0 również włącza tryb pokazowy) |
| `BrowserChannel` | `""` | przeglądarka z systemu: `chrome`, `msedge`; pusta = Chromium z Playwright |
| `ReportDirectory` | `performance` | podkatalog raportów w `artifacts/` |

Nadpisanie bez zmiany pliku: zmienna `TEST_Performance__<Klucz>` (dwa podkreślniki):

```powershell
# PowerShell: 100 użytkowników, po 3 przebiegi
$env:TEST_Performance__VirtualUsers = "100"; $env:TEST_Performance__IterationsPerUser = "3"
dotnet test --filter "Category=performance" --logger "console;verbosity=normal"
```
```bash
# bash: szybkie sprawdzenie na 3 użytkownikach
TEST_Performance__VirtualUsers=3 dotnet test --filter "Category=performance"
```

Asercje `Assertions.Expect` używane w krokach (także w `ExpectLoadedAsync` stron) mają domyślny timeout 5 s.
Krok, w którym strona pojawia się później niż po 5 s, kończy się więc błędem, nawet jeśli `ActionTimeoutMs` jest większy.

## Kryteria zaliczenia

Test przechodzi, gdy **wszystkie** warunki są spełnione:

1. wszystkie przebiegi zostały zarejestrowane (50 × `IterationsPerUser`);
2. nieudane przebiegi ≤ `MaxErrorRatePercent`;
3. błędy HTTP aplikacji ≤ `MaxErrorRatePercent`;
4. p95 każdego kroku ≤ `StepP95ThresholdMs`;
5. p95 pełnego załadowania strony ≤ `PageLoadP95ThresholdMs`.

Przy porażce komunikat wymienia każdy przekroczony próg, np. `p95: 01 Open login page: wynik 617 ms, próg ≤ 50 ms`.
Progi są punktem wyjścia: ustal je z zespołem na podstawie wymagań i wyników z kilku uruchomień.

## Raport

Po każdym teście powstają dwa pliki w `bin/<Config>/net10.0/artifacts/performance/`, dołączone do wyniku testu:

| Plik | Zawartość |
|---|---|
| `<scenariusz>-<data>.md` | parametry, tabela kroków (min, śr., p50, p90, p95, max, porównanie z 1 użytkownikiem), Navigation Timing, tabela progów, błędy HTTP i nieudane kroki |
| `<scenariusz>-<data>.json` | to samo w JSON oraz wszystkie surowe próbki (do dalszej analizy lub wykresów) |

Jak czytać wyniki:
- **p95** mówi, ile czekało 95 % użytkowników; ważniejszy niż średnia, bo pokazuje „ogon” wolnych odpowiedzi.
- **Spowolnienie p50** około ×1 oznacza, że 50 użytkowników nie spowalnia aplikacji; ×2 oznacza dwa razy wolniej niż pojedynczy użytkownik.
- **TTFB** to czas odpowiedzi serwera, najlepszy wskaźnik obciążenia po stronie serwera w tej aplikacji.

## Ograniczenia

- **Generator obciążenia to Twój komputer.** 50 przeglądarek mocno obciąża CPU i pamięć. Gdy komputer nie nadąża,
  czasy rosną przez generator, a nie przez aplikację. Sprawdź obciążenie CPU podczas testu, a w razie wątpliwości
  zmniejsz `VirtualUsers` albo uruchom test na mocniejszej maszynie. Raport podaje liczbę rdzeni generatora.
- Test w przeglądarkach mierzy doświadczenie użytkownika, ale nie zastąpi testu obciążeniowego API
  na setki czy tysiące użytkowników. Do tego służą narzędzia działające na poziomie HTTP, np. k6 lub NBomber.
- Wyniki zależą od sieci i od chwilowego obciążenia serwera Sauce Labs; porównuj kilka uruchomień, a nie jedno.
- Testy generują ruch na zewnętrzny serwis. Uruchamiaj je świadomie i nie podpinaj do CI uruchamianego przy każdym pushu.
