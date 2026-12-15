# Playwright: testy UI Sauce Demo (C# i TypeScript)

Repozytorium zawiera dwie równoważne wersje tych samych testów:

| Katalog | Technologie | Instrukcja |
|---|---|---|
| `SauceDemo.UiTests` | Playwright + C# + NUnit (.NET 10) | ten plik, niżej |
| `SauceDemo.PlaywrightTs` | Playwright + TypeScript (`@playwright/test`) | `SauceDemo.PlaywrightTs/README.md` |

Obie wersje mają te same strony (Page Object), te same 107 scenariuszy (logowanie, produkty, koszyk, checkout, menu, stopka),
jednorazowe logowanie z zapisem sesji oraz zrzut ekranu i trace przy porażce.
W VS Code zadania wersji TypeScript mają prefiks `ts:`.

**Pełna dokumentacja:** [docs/README.md](docs/README.md): architektura, [C#](docs/csharp.md),
[TypeScript](docs/typescript.md), [katalog scenariuszy](docs/scenariusze.md), [znane problemy](docs/znane-problemy.md).

Szybki start wersji TypeScript:
```bash
cd SauceDemo.PlaywrightTs
npm install
npx playwright install --with-deps
npm test
```

---

## Wersja C#

Testowana aplikacja: [Sauce Demo](https://www.saucedemo.com) (login, produkty, koszyk, checkout).

## Wymagania
- .NET SDK 10.0+
- PowerShell (`pwsh`) - potrzebny tylko do instalacji przeglądarek Playwright

## Pierwsze uruchomienie
```bash
cd SauceDemo.UiTests
dotnet build
pwsh bin/Debug/net10.0/playwright.ps1 install --with-deps
dotnet test
```

## Visual Studio Code
1. Otwórz **folder `PlaywrightFramework`** (File -> Open Folder) i zainstaluj polecane rozszerzenia
   (VS Code sam o tym zapyta; głównie *C# Dev Kit*).
2. Uruchom zadanie `playwright: install browsers` (Terminal -> Run Task) - tylko za pierwszym razem.
3. Testy znajdziesz w panelu **Testing** (ikona probówki): Run / Debug przy każdym teście i fixture.
4. Zadania pod `Ctrl+Shift+P` -> *Tasks: Run Task*:
   `build`, `test: all`, `test: smoke`, `test: headed`, `test: firefox`, `test: filter`,
   `playwright: show trace`, `playwright: codegen` (nagrywanie lokatorów).
5. Debug z punktami przerwania: najprościej przez panel Testing -> *Debug Test*.
   Alternatywa: zadanie `test: debug`, a gdy proces się zatrzyma, uruchom konfigurację *Attach do testhost*.

## Przydatne polecenia
```bash
dotnet test --filter "Category=smoke"                 # tylko testy smoke
dotnet test --filter "Category=cart|Category=login"   # kilka kategorii
dotnet test -- Playwright.BrowserName=firefox         # inna przeglądarka
dotnet test -- Playwright.LaunchOptions.Headless=false  # z widocznym oknem
dotnet test -- Playwright.LaunchOptions.SlowMo=300    # spowolnienie (debug)

# Inny adres aplikacji bez zmiany plików (Linux/macOS; w PowerShell: $env:TEST_BaseUrl="...")
TEST_BaseUrl=https://staging.example.com dotnet test

# Debug z Playwright Inspector
PWDEBUG=1 dotnet test --filter "Name~ValidUser_CanLogIn"
```

## Artefakty po porażce
Dla każdego niezaliczonego testu powstaje katalog `bin/<Config>/net10.0/artifacts/<nazwa testu>/`
ze zrzutem ekranu (`screenshot.png`) i śladem (`trace.zip`). Trace otwierasz poleceniem:
```bash
pwsh bin/Debug/net10.0/playwright.ps1 show-trace bin/Debug/net10.0/artifacts/<test>/trace.zip
```

## Struktura
| Katalog | Rola |
|---|---|
| `Base/` | `BaseTest` (konfiguracja kontekstu, trace/screenshot), `AuthenticatedTest` (start z zalogowaną sesją) |
| `Config/` | `TestSettings` (appsettings + zmienne `TEST_*`), ścieżki stanu sesji |
| `Pages/` | Page Objecty: lokatory i akcje, bez asercji |
| `Components/` | Współdzielone fragmenty UI (nagłówek) |
| `Models/` | Dane testowe: użytkownicy, produkty, opcje sortowania |
| `Helpers/` | Metody pomocnicze |
| `Tests/` | Testy + kategorie (`smoke`, `login`, `cart`, ...) |
| `.vscode/` | Zadania, ustawienia, polecane rozszerzenia (w katalogu głównym) |

## Zasady
1. Testy używają asercji webowych Playwright (`Expect(...)`), które same ponawiają sprawdzenie - bez `Thread.Sleep`.
2. Asercje są w testach, Page Objecty tylko zwracają lokatory i wykonują akcje.
3. Akcja przenosząca na nową stronę zwraca jej Page Object (np. `LoginAsAsync` -> `InventoryPage`).
4. Każdy test ma osobny BrowserContext, więc testy są niezależne i można je uruchamiać równolegle.
5. Nowa strona: dziedziczysz po `BasePage`, podajesz `RelativeUrl` i lokatory `DataTest("...")`.
