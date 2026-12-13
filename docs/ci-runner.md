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

## Lokalne CI bez GitHuba (`scripts/ci-local.ps1`)

Te same kroki co oba workflowy, uruchamiane od razu na tym komputerze, bez GitHuba, runnera i dodatkowych narzędzi.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\ci-local.ps1              # oba projekty, ostatni commit
powershell -ExecutionPolicy Bypass -File scripts\ci-local.ps1 -Job cs      # tylko C# (albo -Job ts)
powershell -ExecutionPolicy Bypass -File scripts\ci-local.ps1 -UseWorkingTree   # z niezacommitowanymi zmianami
```

W VS Code: zadanie **`ci: local (C# + TS, jak GitHub Actions)`**.

| Etap | Co robi |
|---|---|
| Checkout | czysta kopia repozytorium z ostatniego commita w `%TEMP%\playwright-framework-ci` (z `-UseWorkingTree`: bieżące pliki bez ignorowanych) |
| C# | `dotnet build -c Release` → Chromium → `dotnet test` bez okien (TRX) → raport HTML z TRX |
| TS | `npm ci` → typecheck → Chromium → `npx playwright test` z `CI=true` |
| Wyniki | `ci-output/<data-godzina>/`: `summary.md`, `cs/TestResults` (`results.trx` + raport `report.html`), `cs/artifacts` (zrzuty, trace), `ts/playwright-report` |

Porażka kroku zatrzymuje dalsze kroki danego zadania (jak w GitHub Actions), a drugie zadanie wykonuje się dalej.
Kod wyjścia: 0, gdy wszystko przeszło, 1 przy porażce. Katalog `ci-output/` jest w `.gitignore`.

## Workflowy pod `act` (bez GitHuba i bez Dockera)

[act](https://github.com/nektos/act) wykonuje pliki `.github/workflows/*.yml` lokalnie. Instalacja: `winget install --id nektos.act -e`,
potem nowe okno terminala (albo restart VS Code), żeby `act` był w `PATH`.

Zadania VS Code (Terminal → Run Task):

| Zadanie | Polecenie |
|---|---|
| `ci: act - lista workflowów` | `act -l` |
| `ci: act - UI tests (C#)` | `act workflow_dispatch -W .github/workflows/ui-tests.yml -P self-hosted=-self-hosted -P windows=-self-hosted --artifact-server-path ci-output/act` |
| `ci: act - UI tests (TypeScript)` | to samo dla `ui-tests-ts.yml` |
| `ci: act - wszystkie workflowy` | oba powyższe po kolei |

`-P self-hosted=-self-hosted -P windows=-self-hosted` każe uruchamiać zadania z `runs-on: [self-hosted, windows]`
bezpośrednio na Windows, bez kontenerów. Ostrzeżenie `Couldn't get a valid docker connection` jest wtedy normalne.
`act` używa bieżących plików z dysku (także niezacommitowanych), a artefakty zapisuje w `ci-output/act/`.

## Workflowy

| Plik | Uruchamia się | Kroki |
|---|---|---|
| `ui-tests.yml` (C#) | push / PR do `main` ze zmianami w `SauceDemo.UiTests/**` lub `scripts/trx2html.js`, ręcznie | build Release → Chromium → `dotnet test` bez okien → podsumowanie → raport HTML → artefakty `test-artifacts-cs` |
| `ui-tests-ts.yml` (TS) | push / PR do `main` ze zmianami w `SauceDemo.PlaywrightTs/**`, ręcznie | `npm ci` → typecheck → Chromium → `npx playwright test` (`CI=true`) → artefakty `playwright-report-ts` |

Zachowanie w CI:
- **bez okien:** C# przez parametry `Playwright.LaunchOptions.Headless=true SlowMo=0` (`.runsettings` zostaje bez zmian
  dla pracy lokalnej), TS przez `headless: !!process.env.CI` w `playwright.config.ts`;
- testy wydajnościowe (`[Explicit]`) i znany błąd (`[Ignore]`) nie są uruchamiane;
- nowy push na tę samą gałąź anuluje trwający przebieg (`concurrency`);
- `actions/checkout` czyści katalog roboczy (`git clean -ffdx`), więc każdy przebieg zaczyna od zera.

## Raporty z testów

| Projekt | Raport | Lokalne CI (`ci-local.ps1`) | GitHub Actions / `act` |
|---|---|---|---|
| C# | `report.html`: kafelki Passed / Failed / Not run / Total, testy pogrupowane według klas, komunikaty błędów i stack trace | `ci-output/<data-godzina>/cs/TestResults/report.html` | artefakt `test-artifacts-cs` → `TestResults/report.html` |
| TS | raport HTML Playwrighta | `ci-output/<data-godzina>/ts/playwright-report/index.html` | artefakt `playwright-report-ts` → `index.html` |

`dotnet test` sam zapisuje tylko plik TRX. Raport HTML robi z niego `scripts/trx2html.js`
(sam Node.js, bez pakietów npm), także gdy część testów nie przeszła. Można go uruchomić ręcznie:

```powershell
node scripts\trx2html.js SauceDemo.UiTests\TestResults\results.trx report.html
```

Raport TS najlepiej otwierać przez `npx playwright show-report <katalog raportu>` (z katalogu `SauceDemo.PlaywrightTs`):
serwer HTTP pozwala obejrzeć też trace.

## Wymagania na komputerze z runnerem

| Narzędzie | Uwagi |
|---|---|
| Windows 10/11 x64 | – |
| .NET 10 SDK | instalacja dla całego komputera (`C:\Program Files\dotnet`, w systemowym PATH) |
| Node.js 20+ | instalacja dla całego komputera (`C:\Program Files\nodejs`, w systemowym PATH); potrzebny też w zadaniu C# (raport HTML) |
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
