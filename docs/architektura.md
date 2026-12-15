# Architektura (wspólna dla C# i TypeScript)

## Warstwy

```
 Testy (Tests/*.cs, tests/*.spec.ts)        scenariusze + asercje
        │ używają
        ▼
 Page Objecty (Pages/, src/pages/)          lokatory + akcje, bez asercji biznesowych
 Komponenty (Components/, src/components/)  fragmenty UI wspólne dla wielu stron (nagłówek)
        │ używają
        ▼
 Modele i helpery (Models/, Helpers/)       dane testowe, konwersje tekstu i cen
        │
        ▼
 Konfiguracja + infrastruktura              ustawienia, klasa bazowa / fixture'y, zapis sesji
```

| Warstwa | C# | TypeScript |
|---|---|---|
| Testy | `Tests/*Tests.cs` | `tests/*.spec.ts` |
| Jednorazowe logowanie | `GlobalSetup.cs` (`[SetUpFixture]`) | `tests/auth.setup.ts` (projekt `setup`) |
| Klasa bazowa testu / hooki | `Base/BaseTest.cs`, `Base/AuthenticatedTest.cs` | `src/fixtures/test.ts` |
| Page Objecty | `Pages/` | `src/pages/` |
| Komponenty (nagłówek, menu boczne, stopka) | `Components/` | `src/components/` |
| Modele | `Models/` | `src/models/` |
| Helpery | `Helpers/StringExtensions.cs` | `src/helpers/strings.ts` |
| Atrapa zewnętrznych stron | `BaseTest.StubExternalSiteAsync` | `stubExternalSite` w `src/helpers/network.ts` |
| Konfiguracja | `appsettings.json`, `.runsettings`, `Config/TestSettings.cs` | `playwright.config.ts`, zmienne środowiskowe |
| Ścieżka sesji | `Config/AuthState.cs` | `src/config/paths.ts` |

## Zasady projektowe

1. **Asercje są w testach.** Page Object wystawia lokatory (`ILocator` / `Locator`) i wykonuje akcje.
   Jedyny wyjątek to `ExpectLoaded`, który służy do synchronizacji, a nie do weryfikacji wymagań.
2. **Akcja, która zmienia stronę, zwraca nowy Page Object** i przed zwróceniem czeka, aż adres będzie poprawny.
   Dzięki temu testy czyta się jak przepływ: `loginAs → InventoryPage → header.openCart → CartPage → checkout → ...`.
3. **Lokatory opierają się na atrybucie `data-test`.** Aplikacja oznacza nim elementy. W C# służy do tego
   metoda `DataTest("...")`, a w TS `testId("...")`, czyli `getByTestId`, bo w konfiguracji ustawiono `testIdAttribute: 'data-test'`.
   Wyjątek: przycisk menu (`#react-burger-menu-btn`) nie ma `data-test`.
4. **Bez sztywnych opóźnień.** Asercje webowe (`Expect(...)` / `expect(...)`) same ponawiają sprawdzenie aż do timeoutu.
5. **Izolacja.** Każdy test dostaje własny `BrowserContext` (cookies i localStorage), więc testy można uruchamiać równolegle w dowolnej kolejności.
6. **Dane testowe są w modelach** (`Users`, `ProductNames`, `CheckoutInfo`, `SortOption`), a nie rozrzucone po testach.
   Wyjątek: przypadki parametryzowane (`TestCase` / tablice w `.spec.ts`) trzymają dane przy teście.

## Przepływ stron

```
LoginPage (/)
   │ loginAs(user)
   ▼
InventoryPage (/inventory.html) ◄──────────────────────────────┐
   │ header.openCart()                                         │
   ▼                                                           │
CartPage (/cart.html) ── continueShopping() ───────────────────┤
   │ checkout()                                                │
   ▼                                                           │
CheckoutInformationPage (/checkout-step-one.html)              │
   │ continueWith(info)                                        │
   ▼                                                           │
CheckoutOverviewPage (/checkout-step-two.html)                 │
   │ finish()                                                  │
   ▼                                                           │
CheckoutCompletePage (/checkout-complete.html) ─ backToProducts()

HeaderComponent.logout() z dowolnej strony po zalogowaniu → LoginPage
```

## Sesja logowania (storage state)

Większość testów zaczyna się od zalogowanego użytkownika. Żeby nie przechodzić ekranu logowania w każdym teście:

1. **Przed wszystkimi testami** jeden proces loguje się jako `standard_user` w Chromium
   i zapisuje cookies oraz localStorage do pliku `standard_user.json`.
2. **Testy „po zalogowaniu”** tworzą kontekst z tego pliku i od razu otwierają `/inventory.html`.
3. **Testy logowania** startują z pustym stanem (C#: dziedziczą po `BaseTest`, a nie `AuthenticatedTest`;
   TS: `test.use({ storageState: { cookies: [], origins: [] } })`).

| | C# | TypeScript |
|---|---|---|
| Kto tworzy plik | `GlobalSetup.CreateAuthenticatedState` | `tests/auth.setup.ts` |
| Lokalizacja pliku | `bin/<Config>/net10.0/.auth/standard_user.json` | `SauceDemo.PlaywrightTs/.auth/standard_user.json` |
| Kto go używa | `AuthenticatedTest.ContextOptions()` → `StorageStatePath` | `use.storageState` we wszystkich projektach przeglądarek |

Katalogi `.auth/` są w `.gitignore`. Plik zawiera sesję i nie powinien trafić do repozytorium.

## Artefakty przy porażce

| | C# | TypeScript |
|---|---|---|
| Zrzut ekranu | `screenshot.png` (pełna strona) | `test-failed-1.png` z konfiguracji + załącznik `full-page screenshot` z fixture'a |
| Trace | `trace.zip` (screenshoty, snapshoty DOM, źródła) | `trace.zip` (`trace: 'retain-on-failure'`) |
| Adres strony | – | załącznik `page url` |
| Gdzie | `bin/<Config>/net10.0/artifacts/<nazwa testu>/` | `test-results/<katalog testu>/` oraz raport HTML `playwright-report/` |
| Podgląd trace | `pwsh bin/Debug/net10.0/playwright.ps1 show-trace <ścieżka>` | `npx playwright show-trace <ścieżka>` lub `npm run report` |

Dla testów zaliczonych trace jest odrzucany, więc nie zajmuje miejsca.

## Równoległość

| | C# | TypeScript |
|---|---|---|
| Jednostka | pojedynczy test (`ParallelScope.All` + `InstancePerTestCase`) | pojedynczy test (`fullyParallel: true`) |
| Liczba wątków / workerów | 4 (`LevelOfParallelism(4)`) | 4 lokalnie, 2 na CI |
| Ponowienia | brak | 0 lokalnie, 1 na CI |

## CI (GitHub Actions)

Dwa niezależne workflowy w `.github/workflows/` działają na **serwerach GitHuba**
(`runs-on: windows-latest`). Uruchamiają się przy push / pull request do `main` ze zmianami w swoim projekcie
oraz ręcznie (`workflow_dispatch`). W CI przeglądarki działają bez okien.

| Workflow | Kroki | Artefakt |
|---|---|---|
| `ui-tests.yml` (C#) | `dotnet build -c Release` → Chromium → `dotnet test` (TRX, bez okien) → podsumowanie (`scripts/test-summary.js`) → raport HTML (`scripts/trx2html.js`) | `test-artifacts-cs`: `bin/Release/net10.0/artifacts` + `TestResults` (`results.trx`, `report.html`) |
| `ui-tests-ts.yml` (TS) | `npm ci` → typecheck → lint → Chromium → `npx playwright test` (`CI=true`) → podsumowanie (`scripts/test-summary.js`) | `playwright-report-ts`: `playwright-report/` + `test-results/` |

Artefakty są wysyłane zawsze (`if: always()`), także gdy testy nie przejdą.
Uruchamianie na GitHubie i lokalnie (`ci-local.ps1`, `act`): [ci-runner.md](ci-runner.md).
