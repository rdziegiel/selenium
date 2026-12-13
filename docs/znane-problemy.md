# Znane problemy i rzeczy do poprawy

## Błędy aplikacji wykryte przez testy

| Błąd | Kroki | Oczekiwane | Faktyczne | Test |
|---|---|---|---|---|
| Reset App State nie odświeża przycisków produktów | lista produktów → Add to cart przy produkcie → menu → Reset App State | licznik koszyka znika, przycisk wraca do „Add to cart” | licznik znika, ale przycisk dalej pokazuje „Remove”; poprawny stan dopiero po przeładowaniu strony | `SideMenuTests.ResetAppState_RestoresAddToCartButtons` (kategoria `known-bug`, `[Ignore]` do 2027-03-31, potem uruchomi się ponownie) |

Uwaga: aplikacja wysyła telemetrię do `events.backtrace.io` z tokenem-zaślepką, co daje w konsoli przeglądarki błędy HTTP 401.
To nie jest błąd testowanej aplikacji. Testy wydajnościowe liczą błędy HTTP tylko dla domeny aplikacji.

## Konfiguracja i kod frameworka

Uwagi znalezione podczas przeglądu konfiguracji. Żadna nie blokuje lokalnego uruchomienia,
ale warto o nich wiedzieć.

## 1. Tryb z widocznym oknem jest domyślny, także na CI

- C#: `.runsettings` ma `Headless=false` i `SlowMo=300`.
- TS: `playwright.config.ts` ma `headless: false`.

Skutki:
- lokalnie każde uruchomienie otwiera okna przeglądarki, a C# jest dodatkowo spowolniony o 300 ms na akcję;
- runner `ubuntu-latest` nie ma serwera X, więc przeglądarka uruchomiona z oknem może nie wystartować
  (Playwright zgłasza wtedy błąd o braku XServera). Workflowy nie używają `xvfb-run` ani nie nadpisują tej opcji.

Propozycja:
- TS: `headless: !!process.env.CI` albo po prostu usunąć linię (domyślnie jest `true`; okno daje `npm run test:headed`);
- C#: w `.runsettings` ustawić `Headless=true` i `SlowMo=0`, a widoczne okno włączać zadaniem `test: headed`
  albo dopisać w workflowie `dotnet test ... -- Playwright.LaunchOptions.Headless=true Playwright.LaunchOptions.SlowMo=0`.

README w katalogu głównym podaje `-- Playwright.LaunchOptions.Headless=false` jako sposób na „widoczne okno”,
czyli opisuje stan sprzed zmiany `.runsettings`.

## 2. Sesja jest zawsze tworzona w Chromium

`GlobalSetup` (C#) i projekt `setup` (TS) logują się zawsze w Chromium, także gdy testy idą w Firefoksie lub WebKicie.
Dla Sauce Demo to nie przeszkadza, bo sesja to cookie i localStorage niezależne od przeglądarki.
Przy aplikacji z sesją zależną od przeglądarki trzeba by tworzyć stan osobno dla każdej z nich.

## 3. `BROWSERS` z literówką uruchamia zero testów (TS)

Nieznane nazwy są po cichu odfiltrowywane. `BROWSERS=chrome` daje tylko projekt `setup` i żadnych testów.
Propozycja: rzucać wyjątek w `playwright.config.ts`, gdy lista po odfiltrowaniu jest pusta lub coś zostało pominięte.

## 4. Podwójny zrzut ekranu przy porażce (TS)

Przy porażce powstaje zrzut z `screenshot: 'only-on-failure'` (widoczna część strony) i drugi,
pełnostronicowy, z fixture'a `testHooks`. To celowe, bo odpowiada wersji C#, ale można zostawić tylko jeden.

## 5. Powtarzany blok `using` w plikach C#

Każdy plik `.cs` zaczyna się tym samym zestawem 9 dyrektyw `using`, w tym nieużywanych i takich,
które importują przestrzeń nazw samego pliku. Można je zastąpić jednym plikiem `GlobalUsings.cs`:

```csharp
global using Microsoft.Playwright;
global using Microsoft.Playwright.NUnit;
global using NUnit.Framework;
global using SauceDemo.UiTests.Base;
global using SauceDemo.UiTests.Components;
global using SauceDemo.UiTests.Config;
global using SauceDemo.UiTests.Helpers;
global using SauceDemo.UiTests.Models;
global using SauceDemo.UiTests.Pages;
```

Obecnie dyrektywy stoją też w `AssemblyInfo.cs`, który nie ma przestrzeni nazw.

## 6. Drobne różnice między wersjami

| Element | C# | TS |
|---|---|---|
| `LoginPage` pola username/password | prywatne | publiczne |
| Viewport | jawnie 1366×768 | z `devices['Desktop Chrome']` (1280×720) |
| `IgnoreHTTPSErrors` | `true` | domyślnie `false` |
| Ponowienia na CI | brak | 1 |
