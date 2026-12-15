# Playwright + TypeScript: testy UI Sauce Demo

To ta sama zawartość co wersja C# (`../SauceDemo.UiTests`): te same strony, te same testy, ta sama struktura.

Pełna dokumentacja: [../docs/typescript.md](../docs/typescript.md) (oraz [../docs/README.md](../docs/README.md)).

## Wymagania
- Node.js 20+ (`node --version`)

## Pierwsze uruchomienie
```bash
cd SauceDemo.PlaywrightTs
npm install
npx playwright install --with-deps
npm test
```

## Przydatne polecenia
```bash
npm run test:smoke        # tylko testy z tagiem @smoke
npm run test:headed       # widoczna przeglądarka, po jednym teście, z opóźnieniem 500 ms
npm run test:ui           # tryb UI Playwright (podgląd, powtarzanie, śledzenie czasu)
npm run test:debug        # Playwright Inspector
npm run report            # raport HTML z ostatniego uruchomienia
npm run codegen           # nagrywanie akcji i lokatorów
npm run typecheck         # sprawdzenie typów bez uruchamiania testów
npm run lint              # wykrywanie pominiętego await (ESLint)

npx playwright test tests/cart.spec.ts          # jeden plik
npx playwright test -g "badge"                  # po nazwie testu
```

Zmienne środowiskowe (PowerShell: `$env:NAZWA="wartość"`, bash: `NAZWA=wartość`):

| Zmienna | Znaczenie | Domyślnie |
|---|---|---|
| `BASE_URL` | adres testowanej aplikacji | `https://www.saucedemo.com` |
| `BROWSERS` | `chromium`, `firefox`, `webkit` (po przecinku) | `chromium` |
| `SLOW_MO` | spowolnienie akcji w ms | `0` |

## Artefakty po porażce
Zrzut ekranu i trace powstają dla testów, które się nie powiodły. Ślad otwierasz poleceniem
`npx playwright show-trace test-results/<katalog testu>/trace.zip` albo z raportu (`npm run report`).

## Struktura (odpowiedniki z wersji C#)
| TypeScript | C# | Rola |
|---|---|---|
| `tests/*.spec.ts` | `Tests/` | scenariusze testowe |
| `tests/auth.setup.ts` | `GlobalSetup.cs` | jednorazowe logowanie, zapis sesji |
| `src/pages/` | `Pages/` | Page Objecty: lokatory i akcje, bez asercji |
| `src/components/` | `Components/` | nagłówek z koszykiem, menu boczne, stopka |
| `src/models/` | `Models/` | użytkownicy, produkty, opcje sortowania |
| `src/helpers/` | `Helpers/` | małe funkcje pomocnicze |
| `src/fixtures/test.ts` | `Base/BaseTest.cs` | fixture'y z gotowymi Page Objectami |
| `playwright.config.ts` | `appsettings.json` + `.runsettings` | konfiguracja, przeglądarki, trace i zrzuty |
