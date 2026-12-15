# Dokumentacja: testy UI Sauce Demo (C# i TypeScript)

Repozytorium zawiera dwa równoważne frameworki testów UI dla aplikacji [Sauce Demo](https://www.saucedemo.com),
napisane na Playwright:

| Projekt | Stos | Uruchamianie |
|---|---|---|
| [`SauceDemo.UiTests`](../SauceDemo.UiTests) | C#, .NET 10, NUnit 4, `Microsoft.Playwright.NUnit` 1.66 | `dotnet test` |
| [`SauceDemo.PlaywrightTs`](../SauceDemo.PlaywrightTs) | TypeScript 5, Node.js 20+, `@playwright/test` 1.65 | `npm test` |

Oba projekty mają tę samą architekturę, te same Page Objecty i te same 107 scenariuszy testowych.
Wyjątek: testy wydajnościowe ([wydajnosc.md](wydajnosc.md)) są tylko w C#.
Różnią się tylko tym, co narzuca dany język i test runner.

## Spis treści

| Dokument | Zawartość |
|---|---|
| [architektura.md](architektura.md) | Wspólne założenia: warstwy, Page Object, sesja logowania, izolacja, artefakty, CI |
| [csharp.md](csharp.md) | Projekt C#: konfiguracja, klasy bazowe, API Page Objectów, uruchamianie, debug, rozbudowa |
| [typescript.md](typescript.md) | Projekt TypeScript: konfiguracja, fixture'y, API Page Objectów, uruchamianie, debug, rozbudowa |
| [ci-runner.md](ci-runner.md) | CI: GitHub Actions (windows-latest), lokalne CI (`ci-local.ps1`, `act`), raporty |
| [wydajnosc.md](wydajnosc.md) | Testy wydajnościowe C#: 50 równoczesnych użytkowników, progi, raport, ograniczenia |
| [scenariusze.md](scenariusze.md) | Katalog wszystkich testów z odpowiednikami C# ↔ TS, tagami i danymi |
| [znane-problemy.md](znane-problemy.md) | Pułapki konfiguracji i rzeczy do poprawy |

## Szybki start

**C#**
```bash
cd SauceDemo.UiTests
dotnet build
pwsh bin/Debug/net10.0/playwright.ps1 install --with-deps
dotnet test
```

**TypeScript**
```bash
cd SauceDemo.PlaywrightTs
npm install
npx playwright install --with-deps
npm test
```

W VS Code otwórz folder główny `PlaywrightFramework`. Zadania (Terminal → Run Task) dla C# nie mają prefiksu,
a zadania dla TypeScriptu mają prefiks `ts:`.
