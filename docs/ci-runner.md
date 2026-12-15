# CI: GitHub Actions i uruchamianie lokalne

Workflowy z `.github/workflows` działają na **serwerach GitHuba** (`runs-on: windows-latest`).
Dla publicznego repozytorium minuty są bez limitu, a na Twoim komputerze nic się nie uruchamia.
Wyniki, logi i artefakty widać na GitHubie w zakładce **Actions**.

```
GitHub (push / pull request / ręcznie)  ──►  maszyna windows-latest  ──►  dotnet test / npx playwright test
                                                                                    │
                  logi, podsumowanie, artefakty (zakładka Actions)  ◄───────────────┘
```

Te same kroki można wykonać lokalnie, bez GitHuba: skryptem `scripts/ci-local.ps1` albo narzędziem `act`
(opis niżej).

## Uruchamianie na GitHubie

| Sposób | Jak |
|---|---|
| Automatycznie | push do `main` albo pull request do `main` ze zmianami w danym projekcie (filtr `paths`) |
| Ręcznie | **Actions** → wybierz workflow → **Run workflow** → gałąź `main` |
| Wyniki | **Actions** → przebieg → podsumowanie (liczby i lista testów, które nie przeszły, zob. [niżej](#podsumowanie-przebiegu)) i sekcja **Artifacts** na dole strony |

Pull requesty z forków też uruchamiają testy, ale na maszynach GitHuba, bez dostępu do sekretów i do Twojego komputera.

## Lokalne CI bez GitHuba (`scripts/ci-local.ps1`)

Te same kroki co oba workflowy, uruchamiane od razu na tym komputerze, bez GitHuba i dodatkowych narzędzi.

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
| TS | `npm ci` → typecheck → lint → Chromium → `npx playwright test` z `CI=true` |
| Wyniki | `ci-output/<data-godzina>/`: `summary.md` (kroki, liczby testów, testy nieudane i niestabilne), `cs/TestResults` (`results.trx` + raport `report.html`), `cs/artifacts` (zrzuty, trace), `ts/playwright-report` |

Porażka kroku zatrzymuje dalsze kroki danego zadania (jak w GitHub Actions), a drugie zadanie wykonuje się dalej.
Kod wyjścia: 0, gdy wszystko przeszło, 1 przy porażce. Katalog `ci-output/` jest w `.gitignore`.

## Workflowy pod `act` (bez GitHuba i bez Dockera)

[act](https://github.com/nektos/act) wykonuje pliki `.github/workflows/*.yml` lokalnie. Instalacja: `winget install --id nektos.act -e`,
potem nowe okno terminala (albo restart VS Code), żeby `act` był w `PATH`.

Zadania VS Code (Terminal → Run Task):

| Zadanie | Polecenie |
|---|---|
| `ci: act - lista workflowów` | `act -l` |
| `ci: act - UI tests (C#)` | `act workflow_dispatch -W .github/workflows/ui-tests.yml -P windows-latest=-self-hosted --artifact-server-path ci-output/act` |
| `ci: act - UI tests (TypeScript)` | to samo dla `ui-tests-ts.yml` |
| `ci: act - wszystkie workflowy` | oba powyższe po kolei |

`-P windows-latest=-self-hosted` każe uruchamiać zadania z `runs-on: windows-latest` bezpośrednio na tym komputerze,
bez kontenerów. Ostrzeżenie `Couldn't get a valid docker connection` jest wtedy normalne.
Kroki `setup-dotnet` / `setup-node` mają `if: ${{ !env.ACT }}`: pod `act` są pomijane i używane są .NET oraz Node.js
zainstalowane na komputerze (`setup-dotnet` nie ma uprawnień do `C:\Program Files\dotnet`).
Artefakty: na GitHubie wysyła je `upload-artifact@v7`, a pod `act` osobny krok z `upload-artifact@v4`
(serwer artefaktów `act` 0.2.x obsługuje tylko protokół v4; na GitHubie ten krok jest pomijany).
`act` używa bieżących plików z dysku (także niezacommitowanych), a artefakty zapisuje w `ci-output/act/`.

## Workflowy

| Plik | Uruchamia się | Kroki |
|---|---|---|
| `ui-tests.yml` (C#) | push / PR do `main` ze zmianami w `SauceDemo.UiTests/**` lub `scripts/*.js`, ręcznie | .NET 10 + Node 22 → build Release → Chromium → `dotnet test` bez okien → podsumowanie → raport HTML → artefakty `test-artifacts-cs` |
| `ui-tests-ts.yml` (TS) | push / PR do `main` ze zmianami w `SauceDemo.PlaywrightTs/**` lub `scripts/test-summary.js`, ręcznie | Node 22 (cache npm) → `npm ci` → typecheck → lint → Chromium → `npx playwright test` (`CI=true`) → podsumowanie → artefakty `playwright-report-ts` |

Zachowanie w CI:
- **bez okien:** C# przez parametry `Playwright.LaunchOptions.Headless=true SlowMo=0` (`.runsettings` zostaje bez zmian
  dla pracy lokalnej), TS przez `headless: !!process.env.CI` w `playwright.config.ts`;
- testy wydajnościowe (`[Explicit]`) i znany błąd (`[Ignore]`) nie są uruchamiane;
- nowy push na tę samą gałąź anuluje trwający przebieg (`concurrency`);
- każdy przebieg dostaje świeżą maszynę wirtualną; artefakty są przechowywane 90 dni (domyślnie).

## Podsumowanie przebiegu

Krok **Test summary** w obu workflowach uruchamia `scripts/test-summary.js` (sam Node.js), także gdy testy nie przeszły.
Na stronie przebiegu widać:

- tabelę z liczbą testów (Passed / Failed / pominięte / Total);
- **Failed tests**: nazwy testów, które nie przeszły, z początkiem komunikatu błędu;
- **Flaky tests** (tylko TS): testy, które przeszły dopiero po ponowieniu. Przebieg jest wtedy zielony,
  ale test jest niestabilny i warto znaleźć przyczynę. C# nie ma ponowień, więc tam każda porażka jest w „Failed tests”;
- **Errors outside tests** (tylko TS): błędy spoza testów, np. wyjątek przy wczytywaniu pliku z testami.

Gdy testy w ogóle nie wystartowały (np. błąd kompilacji), podsumowanie pokazuje „No results”.
`ci-local.ps1` zapisuje to samo w `ci-output/<data-godzina>/summary.md`.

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

## Opcjonalnie: własny runner (tylko repozytorium prywatne)

Zamiast maszyn GitHuba workflowy może wykonywać runner zainstalowany na własnym komputerze
(np. gdy w prywatnym repozytorium kończą się darmowe minuty).

> **Bezpieczeństwo.** Własny runner wykonuje kod z repozytorium na Twoim komputerze. Używaj go **wyłącznie
> w repozytorium prywatnym**: w publicznym dowolny pull request z forka mógłby uruchomić kod na tej maszynie.

1. Na GitHubie: repozytorium → **Settings → Actions → Runners → New self-hosted runner** → **Windows**, **x64**.
   Strona pokazuje polecenia pobrania i **token rejestracyjny** (ważny ok. 1 godziny).
2. Pobranie do `C:\actions-runner` (polecenia „Download” ze strony), potem w PowerShellu **jako administrator**:

   ```powershell
   cd C:\actions-runner
   .\config.cmd --url https://github.com/<właściciel>/<repozytorium> --token <TOKEN> `
       --name $env:COMPUTERNAME --labels windows --work _work --runasservice --unattended
   ```

3. W obu workflowach zmień `runs-on: windows-latest` na `runs-on: [self-hosted, windows]`.
   Kroki `setup-dotnet` / `setup-node` można wtedy usunąć: runner używa .NET 10 SDK i Node.js zainstalowanych
   na komputerze dla wszystkich użytkowników (systemowy `PATH`).

| Czynność | Polecenie / miejsce |
|---|---|
| Stan usługi | `Get-Service actions.runner.*` |
| Zatrzymanie / start | `Stop-Service actions.runner.*` / `Start-Service actions.runner.*` (jako administrator) |
| Logi runnera | `C:\actions-runner\_diag\` |
| Wyrejestrowanie | Settings → Runners → runner → **Remove** (daje token), potem `.\config.cmd remove --token <TOKEN>` |

## Najczęstsze problemy

| Objaw | Przyczyna i rozwiązanie |
|---|---|
| Workflow nie wystartował po pushu | zmiany poza filtrem `paths` (np. tylko `docs/`); uruchom ręcznie przez **Run workflow** |
| Zadanie wisi w stanie „Queued” | przy własnym runnerze: runner offline albo etykiety w `runs-on` nie pasują |
| Testy padają tylko w CI (timeout) | strona saucedemo.com wolniej odpowiada; TS ma w CI 1 ponowienie, C# nie ma ponowień — sprawdź trace w artefaktach |
| Błąd przy pobieraniu Chromium | chwilowy problem z siecią po stronie GitHuba; uruchom ponownie (**Re-run jobs**) |
