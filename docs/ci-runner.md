# CI: lokalny runner GitHub Actions (Windows)

Workflowy z `.github/workflows` wykonuje runner zainstalowany na własnym komputerze z Windows
(`runs-on: [self-hosted, windows]`), a nie serwery GitHuba. Wyniki, logi i artefakty widać na GitHubie
w zakładce **Actions**.

```
GitHub (push / pull request / ręcznie)  ──zadanie──►  runner na PC  ──►  dotnet test / npx playwright test
            ▲                                                                       │
            └──────────── logi, podsumowanie, artefakty (Actions) ◄─────────────────┘
```

Runner łączy się z GitHubem wychodząco (HTTPS), więc nie trzeba otwierać portów.

> **Bezpieczeństwo.** Runner wykonuje kod z repozytorium na Twoim komputerze. Repozytorium musi pozostać
> **prywatne**. W publicznym repozytorium dowolny pull request z forka mógłby uruchomić kod na tej maszynie.

## Workflowy

| Plik | Uruchamia się | Kroki |
|---|---|---|
| `ui-tests.yml` (C#) | push / PR do `main` ze zmianami w `SauceDemo.UiTests/**`, ręcznie | build Release → Chromium → `dotnet test` bez okien → podsumowanie → artefakty `test-artifacts-cs` |
| `ui-tests-ts.yml` (TS) | push / PR do `main` ze zmianami w `SauceDemo.PlaywrightTs/**`, ręcznie | `npm ci` → typecheck → Chromium → `npx playwright test` (`CI=true`) → artefakty `playwright-report-ts` |

Zachowanie w CI:
- **bez okien:** C# przez parametry `Playwright.LaunchOptions.Headless=true SlowMo=0` (`.runsettings` zostaje bez zmian
  dla pracy lokalnej), TS przez `headless: !!process.env.CI` w `playwright.config.ts`;
- testy wydajnościowe (`[Explicit]`) i znany błąd (`[Ignore]`) nie są uruchamiane;
- nowy push na tę samą gałąź anuluje trwający przebieg (`concurrency`);
- `actions/checkout` czyści katalog roboczy (`git clean -ffdx`), więc każdy przebieg zaczyna od zera.

## Wymagania na komputerze z runnerem

| Narzędzie | Uwagi |
|---|---|
| Windows 10/11 x64 | – |
| .NET 10 SDK | instalacja dla całego komputera (`C:\Program Files\dotnet`, w systemowym PATH) |
| Node.js 20+ | instalacja dla całego komputera (`C:\Program Files\nodejs`, w systemowym PATH) |
| Windows PowerShell 5.1 | wbudowany; workflowy używają `shell: powershell`, PowerShell 7 nie jest potrzebny |

Workflowy nie instalują .NET ani Node (`setup-dotnet` / `setup-node`), tylko używają tych z komputera.
Przeglądarkę Chromium instalują same, w profilu konta, na którym działa runner.

## Instalacja runnera

1. Na GitHubie: repozytorium → **Settings → Actions → Runners → New self-hosted runner** → **Windows**, **x64**.
   Strona pokazuje polecenia z adresem i **tokenem rejestracyjnym** (ważnym ok. 1 godziny).
2. W PowerShellu (zwykłym, nie administratora):

   ```powershell
   mkdir C:\actions-runner; cd C:\actions-runner
   # pobranie i rozpakowanie: skopiuj dwa polecenia "Download" ze strony GitHuba (zawierają aktualną wersję)
   ```

3. Rejestracja (w PowerShellu **jako administrator**, bo instaluje usługę Windows):

   ```powershell
   cd C:\actions-runner
   .\config.cmd --url https://github.com/rdziegiel/PlaywrightFramework --token <TOKEN> `
       --name $env:COMPUTERNAME --labels windows --work _work --runasservice --unattended
   ```

   Usługa `actions.runner.*` działa na koncie `NT AUTHORITY\NETWORK SERVICE`, startuje z Windowsem
   i działa w tle, także bez zalogowanego użytkownika.

4. Sprawdzenie: na GitHubie w **Settings → Actions → Runners** runner ma status **Idle**.
5. Pierwszy przebieg: **Actions → UI tests (C#) → Run workflow**.

### Uruchamianie bez usługi (do prób)

Bez `--runasservice` runner działa tylko, gdy jest otwarty: `.\run.cmd` w `C:\actions-runner`, zatrzymanie `Ctrl+C`.

## Obsługa

| Czynność | Polecenie / miejsce |
|---|---|
| Stan usługi | `Get-Service actions.runner.*` |
| Zatrzymanie / start | `Stop-Service actions.runner.*` / `Start-Service actions.runner.*` (jako administrator) |
| Logi runnera | `C:\actions-runner\_diag\` |
| Katalog roboczy (repozytorium, wyniki) | `C:\actions-runner\_work\PlaywrightFramework\` |
| Wyrejestrowanie | Settings → Runners → runner → **Remove** (daje token), potem `.\config.cmd remove --token <TOKEN>` |

## Najczęstsze problemy

| Objaw | Przyczyna i rozwiązanie |
|---|---|
| Zadanie wisi w stanie „Queued” | runner offline: sprawdź usługę i `_diag\`; etykiety w `runs-on` muszą pasować (`self-hosted`, `windows`) |
| `dotnet` / `node` nie znaleziony | narzędzie zainstalowane tylko dla jednego użytkownika; zainstaluj dla całego komputera lub dodaj do systemowego PATH i zrestartuj usługę |
| Testy przekraczają czas przy innych zajęciach na komputerze | runner używa tego samego CPU; testy idą po 4 równolegle (C#) i 2 (TS) |
| Błąd przy pobieraniu Chromium | brak internetu albo proxy; konto usługi nie dziedziczy ustawień proxy użytkownika |
