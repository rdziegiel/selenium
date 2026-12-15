# Projekt C#: `SauceDemo.UiTests`

Playwright for .NET + NUnit 4, `net10.0`. Klasy testowe dziedziczą po `PageTest` z pakietu `Microsoft.Playwright.NUnit`,
który dla każdego testu tworzy `Browser`, `Context` i `Page`.

## Wymagania

- .NET SDK 10.0+
- PowerShell 7 (`pwsh`), tylko do skryptu `playwright.ps1` (instalacja przeglądarek, trace viewer, codegen)

## Pakiety (`SauceDemo.UiTests.csproj`)

| Pakiet | Wersja | Po co |
|---|---|---|
| `Microsoft.Playwright.NUnit` | 1.66.0 | Playwright + bazowa klasa `PageTest`, asercje `Expect(...)` |
| `NUnit` / `NUnit3TestAdapter` / `NUnit.Analyzers` | 4.3.2 / 4.6.0 / 4.5.0 | runner testów i analizatory |
| `Microsoft.NET.Test.Sdk` | 17.12.0 | integracja z `dotnet test` |
| `Microsoft.Extensions.Configuration.*` (Json, Binder, EnvironmentVariables) | 8.0.x | wczytywanie `TestSettings` |

Projekt ma włączone `Nullable` i `ImplicitUsings`. `RunSettingsFilePath` wskazuje na `.runsettings`,
więc `dotnet test` zawsze go używa i nie trzeba podawać `--settings`.

## Struktura

```
SauceDemo.UiTests/
├── AssemblyInfo.cs            równoległość: wszystkie testy (ParallelScope.All), instancja na test, 4 wątki
├── GlobalSetup.cs             [SetUpFixture]: jednorazowe logowanie i zapis sesji
├── appsettings.json           ustawienia frameworka (TestSettings)
├── .runsettings               ustawienia Playwright.NUnit (przeglądarka, headless, SlowMo, ExpectTimeout)
├── Base/
│   ├── BaseTest.cs            kontekst, timeouty, trace i screenshot przy porażce
│   └── AuthenticatedTest.cs   start z zapisaną sesją, otwarta strona produktów
├── Config/
│   ├── TestSettings.cs        model ustawień + ładowanie (json → json środowiska → zmienne TEST_*)
│   └── AuthState.cs           ścieżka do pliku storage state
├── Pages/                     Page Objecty
├── Components/                HeaderComponent
├── Models/                    User/Users, Product/ProductNames, CheckoutInfo, SortOption
├── Helpers/StringExtensions.cs
├── Performance/               infrastruktura testów wydajnościowych (LoadRunner, VirtualUser, metryki, raport)
└── Tests/                     LoginTests, InventoryTests, CartTests, CheckoutTests, ProductDetailsTests, PerformanceTests
```

> `GlobalSetup` musi zostać w przestrzeni nazw `SauceDemo.UiTests` (w korzeniu projektu).
> NUnit uruchamia `[SetUpFixture]` tylko dla testów z tej samej przestrzeni nazw i przestrzeni podrzędnych.

## Konfiguracja

Ustawienia są w dwóch miejscach, bo dotyczą dwóch różnych warstw.

### 1. `appsettings.json` → `TestSettings` (framework)

| Klucz | Domyślnie | Znaczenie |
|---|---|---|
| `BaseUrl` | `https://www.saucedemo.com` | adres aplikacji; Page Objecty używają adresów względnych |
| `DefaultTimeoutMs` | `10000` | timeout akcji (`Context.SetDefaultTimeout`) |
| `NavigationTimeoutMs` | `30000` | timeout nawigacji |
| `TraceOnFailure` | `true` | nagrywaj trace i zapisz go, gdy test nie przejdzie |
| `ScreenshotOnFailure` | `true` | zrzut pełnej strony, gdy test nie przejdzie |
| `ArtifactsDirectory` | `artifacts` | katalog artefaktów, względny do katalogu wyjściowego (`bin/...`) |

Kolejność źródeł (późniejsze nadpisują wcześniejsze):

1. `appsettings.json` (wymagany)
2. `appsettings.{TEST_ENV}.json` (opcjonalny), np. `TEST_ENV=staging` → `appsettings.staging.json`
3. zmienne środowiskowe z prefiksem `TEST_`, np. `TEST_BaseUrl`, `TEST_TraceOnFailure=false`

Pliki `appsettings*.json` są kopiowane do katalogu wyjściowego (`CopyToOutputDirectory`).
Ustawienia wczytują się raz na proces (`TestSettings.Current`).

```powershell
# PowerShell
$env:TEST_BaseUrl = "https://staging.example.com"; dotnet test
```
```bash
# bash
TEST_BaseUrl=https://staging.example.com dotnet test
```

### 2. `.runsettings` → Playwright.NUnit (przeglądarka)

| Ustawienie | Wartość w repo | Nadpisanie z wiersza poleceń |
|---|---|---|
| `BrowserName` | `chromium` | `dotnet test -- Playwright.BrowserName=firefox` |
| `ExpectTimeout` | `5000` | `-- Playwright.ExpectTimeout=10000` |
| `LaunchOptions.Headless` | `false` | `-- Playwright.LaunchOptions.Headless=true` |
| `LaunchOptions.SlowMo` | `300` | `-- Playwright.LaunchOptions.SlowMo=0` |

> Domyślnie testy uruchamiają się **z widocznym oknem i spowolnieniem 300 ms**. Do szybkiego uruchomienia lokalnie
> dodaj `-- Playwright.LaunchOptions.Headless=true Playwright.LaunchOptions.SlowMo=0`.

### Kontekst przeglądarki (`BaseTest.ContextOptions`)

`BaseURL` z ustawień, viewport 1366×768, `Locale = "en-US"`, `IgnoreHTTPSErrors = true`.
`AuthenticatedTest` dodaje `StorageStatePath = AuthState.StandardUser`.

## Infrastruktura testów

### `GlobalSetup`

`[OneTimeSetUp]` przed wszystkimi testami:
uruchamia Chromium bez okna (niezależnie od `.runsettings`) → `LoginPage.OpenAsync` → `LoginAsAsync(Users.Standard)` →
sprawdza nagłówek „Products” → zapisuje `StorageStateAsync` do `AuthState.StandardUser`.
Jeśli ten krok się nie uda, wszystkie testy w projekcie dostają błąd setupu.

### `BaseTest : PageTest`

| Element | Kiedy | Co robi |
|---|---|---|
| `Settings` | – | skrót do `TestSettings.Current` |
| `ContextOptions()` | tworzenie kontekstu | opcje kontekstu (patrz wyżej); można je nadpisać w klasie pochodnej |
| `ConfigureContext()` `[SetUp]` | przed testem | ustawia timeouty i (gdy `TraceOnFailure`) startuje tracing |
| `CollectArtifactsOnFailure()` `[TearDown]` | po teście, **przed** zamknięciem kontekstu | przy porażce zapisuje `screenshot.png` i `trace.zip`, dołącza je do wyniku (`TestContext.AddTestAttachment`); przy sukcesie zatrzymuje tracing bez zapisu |

Nazwa katalogu artefaktów to nazwa testu z niedozwolonymi znakami zamienionymi na `_`, obcięta do 100 znaków.

### `AuthenticatedTest : BaseTest`

Kontekst ładuje zapisaną sesję, a `[SetUp] OpenInventory()` otwiera `/inventory.html`.
Test ma gotową właściwość `Inventory` (`InventoryPage`).
NUnit wykonuje `[SetUp]` od klasy bazowej, więc kolejność to: `ConfigureContext` → `OpenInventory` → `[SetUp]` klasy testowej.

### Równoległość (`AssemblyInfo.cs`)

| Atrybut | Znaczenie |
|---|---|
| `[assembly: Parallelizable(ParallelScope.All)]` | równolegle idą klasy testowe i testy wewnątrz jednej klasy |
| `[assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]` | każdy test dostaje własną instancję klasy testowej, a więc własne `Page`, `Context`, `Inventory` |
| `[assembly: LevelOfParallelism(4)]` | najwyżej 4 testy naraz |

Liczbę wątków można zmienić bez edycji kodu: `dotnet test -- NUnit.NumberOfTestWorkers=2`
(`=0` wyłącza równoległość, przydatne przy debugowaniu).

Zasady dla nowych testów:
- stan testu ustawiaj w `[SetUp]` albo w samym teście; pola klasy **nie** przechodzą z testu do testu;
- nie używaj pól `static` do przechowywania danych testu (wyjątek: tylko do odczytu, np. `TestSettings.Current`);
- test nie może zależeć od kolejności ani od skutków innego testu (np. zawartości koszyka);
- `[OneTimeSetUp]` w klasie testowej działa na innej instancji niż testy, więc ustawione w nim pola instancji nie będą widoczne w testach.
  Wspólny stan dla wszystkich testów przygotowuj w `GlobalSetup` (np. jak zapis sesji).

## API Page Objectów

Wszystkie strony dziedziczą po `BasePage(IPage page)`:

| Członek | Opis |
|---|---|
| `abstract string RelativeUrl` | adres względny strony |
| `Task OpenAsync()` | `GotoAsync(RelativeUrl)` + `ExpectLoadedAsync()` |
| `Task ExpectLoadedAsync()` | czeka, aż URL kończy się na `RelativeUrl`, opcjonalnie z parametrami `?...` (asercja z ponawianiem) |
| `protected ILocator DataTest(string)` | lokator `[data-test='...']` |

| Klasa | `RelativeUrl` | Lokatory | Akcje |
|---|---|---|---|
| `LoginPage` | `/` | `LoginButton`, `ErrorMessage`, `ErrorCloseButton` (prywatne: `UsernameInput`, `PasswordInput`) | `LoginAsync(username, password)`, `CloseErrorAsync()`; `LoginAsAsync(User)` → `InventoryPage` |
| `InventoryPage` | `/inventory.html` | `Header`, `Footer`, `Title`, `Items`, `ItemNames`, `ItemPrices`, `Item(name)`, `AddToCartButton(name)`, `RemoveButton(name)` | `AddToCartAsync(name)`, `RemoveFromCartAsync(name)`, `SortByAsync(SortOption)`, `GetProductsAsync()` → `IReadOnlyList<Product>`; `OpenProductAsync(name)`, `OpenProductByImageAsync(name)` → `ProductDetailsPage` |
| `ProductDetailsPage` | `/inventory-item.html` (+ `?id=`) | `Header`, `Name`, `Description`, `Price`, `AddToCartButton`, `RemoveButton` | `AddToCartAsync()`, `RemoveFromCartAsync()`; `BackToProductsAsync()` → `InventoryPage` |
| `CartPage` | `/cart.html` | `Header`, `Items`, `ItemNames`, `Item(name)`, `CheckoutButton` | `RemoveAsync(name)`; `OpenProductAsync(name)` → `ProductDetailsPage`; `CheckoutAsync()` → `CheckoutInformationPage`; `ContinueShoppingAsync()` → `InventoryPage` |
| `CheckoutInformationPage` | `/checkout-step-one.html` | `ErrorMessage`, `ErrorCloseButton` | `FillAsync(CheckoutInfo)`, `SubmitAsync()` (bez czekania na przejście), `CloseErrorAsync()`; `ContinueAsync(CheckoutInfo)` → `CheckoutOverviewPage`; `CancelAsync()` → `CartPage` |
| `CheckoutOverviewPage` | `/checkout-step-two.html` | `ItemNames`, `Subtotal`, `Tax`, `Total` | `FinishAsync()` → `CheckoutCompletePage`; `CancelAsync()` → `InventoryPage` |
| `CheckoutCompletePage` | `/checkout-complete.html` | `Header` (nagłówek „Thank you…”), `GeneratePdfOrderButton` | `BackToProductsAsync()` → `InventoryPage`; `GeneratePdfOrderAsync()` → `IDownload` |
| `DynamicCatalogLazyLoadPage` | `/dynamic-catalog-lazy-load.html` | `LoadedProductNames`, `ProductName(i)`, `Placeholders` | `ScrollToPlaceholdersAsync()` (wyzwala doładowanie) |
| `DynamicCatalogSpinnerPage` | `/dynamic-catalog-spinner.html` | `ProductNames` | – |
| `DynamicCatalogSliderPage` | `/dynamic-catalog-slider.html` | `CurrentProductName`, `Dots`, `Dot(i)`, `ActiveDot` | `PauseAutoplayAsync()`, `ShowProductAsync(i)`, `GetActiveIndexAsync()`, `GetDotProductNameAsync(i)` |
| `HeaderComponent` | – | `CartLink`, `CartBadge`, `Menu` | `OpenCartAsync()` → `CartPage`; `LogoutAsync()` → `LoginPage` |
| `SideMenuComponent` | – | `OpenButton`, `CloseButton`, `Panel`, linki: `AllItems`, `DynamicCatalog` (+ `LazyLoad`, `Spinner`, `Slider`), `About`, `Logout`, `ResetAppState` | `OpenAsync()`, `CloseAsync()`, `IsOpenAsync()`, `GoToAllItemsAsync()`, `ToggleDynamicCatalogAsync()`, `Open…CatalogAsync()`, `ClickAboutAsync()`, `LogoutAsync()`, `ResetAppStateAsync()`; akcje same otwierają menu |
| `FooterComponent` | – | `XLink`, `FacebookLink`, `LinkedInLink`, `SocialLink(dataTest)` | – |

Przyciski produktów mają `data-test` budowany z nazwy: `add-to-cart-{slug}` i `remove-{slug}`,
gdzie slug to `"Sauce Labs Backpack".ToSlug()` → `sauce-labs-backpack`.

## Modele i helpery

| Typ | Zawartość |
|---|---|
| `User(Username, Password)`, `Users` | `Standard`, `LockedOut`, `Problem` (hasło `secret_sauce`, publiczne dane demo) |
| `Product(Name, Price)`, `ProductNames` | `Backpack`, `BikeLight`, `BoltTShirt` |
| `CheckoutInfo(FirstName, LastName, PostalCode)` | `CheckoutInfo.Valid` = Jan / Kowalski / 30-001 |
| `SortOption` + `ToValue()` | `NameAscending`→`az`, `NameDescending`→`za`, `PriceAscending`→`lohi`, `PriceDescending`→`hilo` |
| `StringExtensions` | `ToSlug()`, `ToPrice()` (`"$29.99"` → `29.99m`, kultura niezmienna), `ToPriceText()` (`29.99m` → `"$29.99"`) |

## Uruchamianie

```bash
dotnet test                                              # wszystko
dotnet test --filter "Category=smoke"                    # tylko smoke
dotnet test --filter "Category=cart|Category=login"      # kilka kategorii
dotnet test --filter "FullyQualifiedName~CheckoutTests"  # jedna klasa
dotnet test --filter "Name~ValidUser_CanLogIn"           # jeden test
dotnet test -- Playwright.BrowserName=firefox            # inna przeglądarka (chromium | firefox | webkit)
dotnet test -- Playwright.LaunchOptions.Headless=true Playwright.LaunchOptions.SlowMo=0   # szybko, bez okna
```

Kategorie na klasach: `login`, `inventory`, `cart`, `checkout`, `product`, `menu`, `dynamic-catalog`, `footer`, `performance`
(`performance` jest `[Explicit]`, zob. [wydajnosc.md](wydajnosc.md)). Kategorie przekrojowe:
- `smoke`: najważniejsze scenariusze; w testach parametryzowanych przez `[TestCase(..., Category = "smoke")]`, żeby objąć tylko jeden przypadek;
- `buttons`: zestaw testów wszystkich przycisków aplikacji (`dotnet test --filter Category=buttons`), zob. [scenariusze.md](scenariusze.md);
- `known-bug`: test opisujący znany błąd aplikacji, pominięty przez `[Ignore(..., Until = ...)]` do podanej daty.

### VS Code

| Zadanie | Polecenie |
|---|---|
| `build` (domyślne zadanie budowania) | `dotnet build -c Debug` |
| `clean` | `dotnet clean` |
| `playwright: install browsers` | build + `playwright.ps1 install --with-deps` |
| `test: all` (domyślne zadanie testów) | `dotnet test` |
| `test: smoke` | `--filter Category=smoke` |
| `test: headed (widoczna przeglądarka)` | `Headless=false`, `SlowMo=300` |
| `test: firefox` | `BrowserName=firefox` |
| `test: filter (podaj wyrażenie)` | pyta o filtr NUnit |
| `test: debug (czeka na debugger)` | `VSTEST_HOST_DEBUG=1`; potem konfiguracja *Attach do testhost* |
| `playwright: show trace` | pyta o ścieżkę do `trace.zip` |
| `playwright: codegen` | nagrywanie akcji na saucedemo.com |

Najprostszy debug z breakpointami: panel **Testing** → *Debug Test*.
Playwright Inspector: `PWDEBUG=1 dotnet test --filter "Name~..."` (PowerShell: `$env:PWDEBUG=1`).

## Rozbudowa

### Nowa strona

Wzorem jest `Pages/ProductDetailsPage.cs` (ostatnio dodana strona):

1. klasa `sealed`, konstruktor główny `(IPage page) : BasePage(page)`;
2. `RelativeUrl` bez parametrów zapytania (`ExpectLoadedAsync` dopuszcza `?id=...`);
3. lokatory jako właściwości `ILocator` przez `DataTest("...")`, metody z sufiksem `Async`;
4. akcja zmieniająca stronę zwraca nowy Page Object po `ExpectLoadedAsync()`;
5. metoda wejścia na stronę w Page Objecie, z którego się na nią przechodzi (np. `InventoryPage.OpenProductAsync`).

### Nowy test

- wymaga zalogowania → dziedzicz po `AuthenticatedTest` (masz gotowe `Inventory`);
- zaczyna bez sesji → dziedzicz po `BaseTest`;
- dodaj `[TestFixture, Category("<obszar>")]`, a dla najważniejszego scenariusza `[Category("smoke")]`;
- asercje pisz przez `Expect(...)` z `PageTest`, nie przez `Assert.That` na tekście pobranym ręcznie;
- dane do wielu wariantów podawaj przez `[TestCase(...)]`.

### Inny użytkownik z zapisaną sesją

Dodaj ścieżkę w `AuthState`, zapisz jej stan w `GlobalSetup` i nadpisz `ContextOptions()` w nowej klasie bazowej,
analogicznie do `AuthenticatedTest`.
