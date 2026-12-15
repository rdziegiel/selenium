# Zasady projektu

Testy UI aplikacji [Sauce Demo](https://www.saucedemo.com) w Playwright, w dwóch równoległych wersjach:

- `SauceDemo.UiTests`: C#, NUnit, .NET 10
- `SauceDemo.PlaywrightTs`: TypeScript, `@playwright/test`

Szczegóły są w `docs/` (spis: `docs/README.md`). Przed większą zmianą przeczytaj `docs/architektura.md`
oraz `docs/csharp.md` lub `docs/typescript.md`.

## Język

- Odpowiedzi, dokumentacja, komentarze w kodzie i opisy commitów: po polsku, z polskimi znakami.
- Nazwy klas, metod, zmiennych i testów: po angielsku.
- Skrypty w krokach workflowów (`run:`) i `scripts/*.ps1`: tylko ASCII, bo Windows PowerShell 5.1 psuje polskie znaki.

## Zgodność C# i TypeScript

- Obie wersje mają te same scenariusze, Page Objecty i dane testowe. Nowy lub zmieniony test wprowadzaj w obu.
- Wyjątek: testy wydajnościowe (`Performance/`, `PerformanceTests`) są tylko w C#.
- Po zmianie testów zaktualizuj `docs/scenariusze.md` (odpowiedniki C# ↔ TS i liczby w podsumowaniu).
- Kategorie NUnit `smoke`, `buttons` i `known-bug` odpowiadają tagom `@smoke`, `@buttons` i `@known-bug`.

## Zasady kodu

- Asercje biznesowe są w testach. Page Objecty i komponenty wystawiają lokatory i akcje;
  asercji używają tylko do synchronizacji (np. `ExpectLoaded`, otwieranie menu).
- Akcja, która przenosi na inną stronę, czeka na jej załadowanie i zwraca jej Page Object.
- Lokatory opieraj na `data-test`: `DataTest("...")` w C#, `testId('...')` w TS. Selektor CSS tylko, gdy atrybutu brak.
- Bez sztywnych opóźnień (`Thread.Sleep`, `Task.Delay`, `waitForTimeout`). Używaj asercji webowych, które same ponawiają próby.
  Wyjątek: `Performance/`, gdzie opóźnienia symulują użytkowników.
- Testy są niezależne i działają równolegle. Nie przekazuj stanu między nimi.
- Testy po zalogowaniu korzystają z zapisanej sesji: `AuthenticatedTest` w C#, domyślny `storageState` w TS.
- W TS importuj `test` i `expect` z `src/fixtures/test`, nie z `@playwright/test` (wyjątek: `auth.setup.ts`).
- Zewnętrzne strony podmieniaj atrapą: `StubExternalSiteAsync` w C#, `stubExternalSite` w TS.
- Menu boczne otwieraj przez `SideMenuComponent`. Zawiera obejście błędu aplikacji, zob. `docs/znane-problemy.md`.
- Gdy test wykryje błąd aplikacji, nie osłabiaj asercji. Oznacz test jako `known-bug`, pomiń go z datą końcową
  i opisz błąd w `docs/znane-problemy.md`.

## Polecenia

Przed zakończeniem zmian uruchom sprawdzenia dla zmienionego projektu.

TypeScript (w `SauceDemo.PlaywrightTs`):

```bash
npm ci
npm run typecheck
npm run lint
CI=true npx playwright test                 # bez okien; w PowerShell: $env:CI='true'
CI=true npx playwright test --grep @smoke
```

C# (w `SauceDemo.UiTests`; bez parametrów po `--` testy otwierają okna i działają wolniej):

```bash
dotnet build
dotnet test -- Playwright.LaunchOptions.Headless=true Playwright.LaunchOptions.SlowMo=0
dotnet test --filter "Category=smoke" -- Playwright.LaunchOptions.Headless=true Playwright.LaunchOptions.SlowMo=0
```

Po zmianie wersji Playwright zainstaluj przeglądarki ponownie: `npx playwright install chromium` w TS,
`bin/Debug/net10.0/playwright.ps1 install chromium` w C#.

Testów wydajnościowych (`Category=performance`) nie uruchamiaj bez wyraźnej prośby: obciążają publiczną aplikację.

## CI

- Workflowy w `.github/workflows/` uruchamiają się przy push i pull requeście do `main`, gdy zmienią się pliki danego projektu.
- Zmieniając kroki workflowu, zmień też `scripts/ci-local.ps1`, który odtwarza je lokalnie.
