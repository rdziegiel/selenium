# Projekt TypeScript: `SauceDemo.PlaywrightTs`

`@playwright/test` 1.65 + TypeScript 5 (`strict`). Odpowiednik 1:1 projektu C#: te same strony, testy i dane.

## Wymagania

- Node.js 20+ (CI używa Node 22)

## Zależności (`package.json`, wszystkie dev)

| Pakiet | Po co |
|---|---|
| `@playwright/test` | runner, przeglądarki, asercje `expect` |
| `typescript`, `@types/node` | sprawdzanie typów (`npm run typecheck`) |
| `eslint`, `typescript-eslint` | wykrywanie pominiętego `await` (`npm run lint`, reguły w `eslint.config.mjs`) |
| `cross-env` | ustawianie zmiennych środowiskowych w skryptach npm niezależnie od systemu |

## Struktura

```
SauceDemo.PlaywrightTs/
├── playwright.config.ts     konfiguracja: projekty, przeglądarki, timeouty, trace, zrzuty
├── tsconfig.json            strict, ES2022, commonjs; obejmuje src/, tests/, config
├── tests/
│   ├── auth.setup.ts        projekt "setup": jednorazowe logowanie i zapis sesji
│   ├── login.spec.ts
│   ├── inventory.spec.ts
│   ├── cart.spec.ts
│   ├── checkout.spec.ts
│   ├── product-details.spec.ts
│   ├── product-buttons.spec.ts
│   ├── side-menu.spec.ts
│   ├── dynamic-catalog.spec.ts
│   └── footer.spec.ts
└── src/
    ├── fixtures/test.ts     własny `test` z fixture'ami i hookami przed/po teście
    ├── config/paths.ts      ścieżka do pliku sesji (.auth/standard_user.json)
    ├── pages/               Page Objecty
    ├── components/          HeaderComponent, SideMenuComponent, FooterComponent
    ├── models/              user, product, checkoutInfo, sortOption
    └── helpers/             strings.ts (toSlug, toPrice, toPriceText), network.ts (stubExternalSite), knownBug.ts (skipKnownBug)
```

## Konfiguracja (`playwright.config.ts`)

### Zmienne środowiskowe

| Zmienna | Znaczenie | Domyślnie |
|---|---|---|
| `BASE_URL` | adres testowanej aplikacji | `https://www.saucedemo.com` |
| `BROWSERS` | lista przeglądarek po przecinku: `chromium`, `firefox`, `webkit` | `chromium` |
| `SLOW_MO` | spowolnienie każdej akcji w ms | `0` |
| `CI` | włącza tryb CI: `forbidOnly`, 1 ponowienie, 2 workery | brak |

```powershell
$env:BROWSERS = "chromium,firefox"; npm test          # PowerShell
```
```bash
BROWSERS=chromium,firefox npm test                     # bash
```

Nieznana nazwa albo pusta lista w `BROWSERS` przerywa uruchomienie z komunikatem błędu.

### Najważniejsze ustawienia

| Ustawienie | Wartość |
|---|---|
| `testDir` / `outputDir` | `./tests` / `test-results` |
| `fullyParallel` | `true` (równolegle także testy w jednym pliku) |
| `workers` | 4 lokalnie, 2 na CI |
| `retries` | 0 lokalnie, 1 na CI |
| `timeout` | 30 s na test |
| `expect.timeout` | 5 s |
| `actionTimeout` / `navigationTimeout` | 10 s / 30 s |
| `testIdAttribute` | `data-test`, więc `getByTestId('x')` szuka `[data-test="x"]` |
| `locale` | `en-US` |
| `trace` | `retain-on-failure` |
| `screenshot` | `only-on-failure` |
| `headless` | `false`: testy domyślnie uruchamiają się z widocznym oknem |
| `reporter` | `list` w konsoli + `html` (bez automatycznego otwierania); w CI także `json` (`test-results/results.json`) dla podsumowania przebiegu |

### Projekty

| Projekt | Pliki | Zależy od | Sesja |
|---|---|---|---|
| `setup` | `auth.setup.ts` | – | tworzy `.auth/standard_user.json` (zawsze w Desktop Chrome) |
| `chromium` / `firefox` / `webkit` (wg `BROWSERS`) | `*.spec.ts` | `setup` | `storageState: .auth/standard_user.json` |

Projekt `setup` uruchamia się automatycznie przed testami, także gdy uruchamiasz pojedynczy plik.

## Fixture'y (`src/fixtures/test.ts`)

Testy importują `test` i `expect` z `src/fixtures/test`, a nie bezpośrednio z `@playwright/test`.

| Fixture | Typ | Opis |
|---|---|---|
| `loginPage` | `LoginPage` | Page Object strony logowania (jeszcze nie otwarty) |
| `inventoryPage` | `InventoryPage` | Page Object listy produktów (jeszcze nie otwarty) |
| `testHooks` | `void`, `auto: true` | uruchamia się w każdym teście; odpowiednik `[SetUp]`/`[TearDown]` z `BaseTest` |

`testHooks`:
- **przed testem:** loguje `▶ START: <plik › describe › test>`;
- **po teście:** gdy test nie przeszedł, dołącza zrzut pełnej strony (`full-page screenshot`) i adres (`page url`);
  zawsze loguje `■ END: <test> -> <status> (<czas> ms)`.

Odpowiedniki NUnit:

| NUnit (C#) | Playwright Test (TS) |
|---|---|
| `[SetUpFixture]` + `[OneTimeSetUp]` (`GlobalSetup`) | projekt `setup` (`auth.setup.ts`) |
| `[SetUp]` / `[TearDown]` w `BaseTest` | fixture `testHooks` |
| `[SetUp]` w `AuthenticatedTest` / klasie testowej | `test.beforeEach` w `test.describe` |
| `[TestCase(...)]` | pętla `for` nad tablicą danych, generująca `test(...)` |
| `[Category("smoke")]` | `{ tag: '@smoke' }` |
| `[Ignore(..., Until = "2027-03-31")]` | `skipKnownBug('2027-03-31', '...')` na początku testu |
| dziedziczenie po `BaseTest` zamiast `AuthenticatedTest` | `test.use({ storageState: { cookies: [], origins: [] } })` |

## API Page Objectów

`BasePage` (abstrakcyjna, konstruktor `(page: Page)`):

| Członek | Opis |
|---|---|
| `abstract relativeUrl: string` | adres względny |
| `open()` | `page.goto(relativeUrl)` + `expectLoaded()` |
| `expectLoaded()` | czeka, aż URL kończy się na `relativeUrl` (dopuszcza parametry zapytania) |
| `protected testId(id)` | `page.getByTestId(id)` |

| Klasa | `relativeUrl` | Lokatory | Akcje |
|---|---|---|---|
| `LoginPage` | `/` | `usernameInput`, `passwordInput`, `loginButton`, `errorMessage`, `errorCloseButton` | `login(username, password)`; `closeError()`; `loginAs(user)` → `InventoryPage` |
| `InventoryPage` | `/inventory.html` | `header`, `footer`, `title`, `items`, `itemNames`, `itemPrices`, `item(name)`, `addToCartButton(name)`, `removeButton(name)` | `addToCart(name)`, `removeFromCart(name)`, `sortBy(option)`, `getProducts()` → `Product[]`; `openProduct(name)`, `openProductByImage(name)` → `ProductDetailsPage` |
| `ProductDetailsPage` | `/inventory-item.html` | `header`, `name`, `description`, `price`, `addToCartButton`, `removeButton` | `addToCart()`, `removeFromCart()`; `backToProducts()` → `InventoryPage` |
| `CartPage` | `/cart.html` | `header`, `items`, `itemNames`, `item(name)`, `checkoutButton` | `remove(name)`; `openProduct(name)` → `ProductDetailsPage`; `checkout()` → `CheckoutInformationPage`; `continueShopping()` → `InventoryPage` |
| `CheckoutInformationPage` | `/checkout-step-one.html` | `errorMessage`, `errorCloseButton` | `fill(info)`, `submit()` (bez czekania na przejście); `closeError()`; `cancel()` → `CartPage`; `continueWith(info)` → `CheckoutOverviewPage` |
| `CheckoutOverviewPage` | `/checkout-step-two.html` | `itemNames`, `subtotal`, `tax`, `total` | `finish()` → `CheckoutCompletePage`; `cancel()` → `InventoryPage` |
| `CheckoutCompletePage` | `/checkout-complete.html` | `header`, `generatePdfOrderButton` | `generatePdfOrder()` → `Download`; `backToProducts()` → `InventoryPage` |
| `DynamicCatalogLazyLoadPage` | `/dynamic-catalog-lazy-load.html` | `loadedProductNames`, `placeholders`, `productName(index)` | `scrollToPlaceholders()` |
| `DynamicCatalogSpinnerPage` | `/dynamic-catalog-spinner.html` | `productNames` | – |
| `DynamicCatalogSliderPage` | `/dynamic-catalog-slider.html` | `currentProductName`, `dots`, `activeDot`, `dot(index)` | `pauseAutoplay()`, `showProduct(index)`, `getActiveIndex()`, `getDotProductName(index)` |
| `HeaderComponent` | – | `cartLink`, `cartBadge`, `menu` | `openCart()` → `CartPage`; `logout()` → `LoginPage` |
| `SideMenuComponent` | – | `panel`, `openButton`, `closeButton`, linki menu (`allItemsLink`, `aboutLink`, ...) | `open()` (czeka na ustabilizowane menu, zob. [znane-problemy.md](znane-problemy.md)), `close()`, `goToAllItems()`, `toggleDynamicCatalog()`, `openLazyLoadCatalog()`, `openSpinnerCatalog()`, `openSliderCatalog()`, `clickAbout()`, `resetAppState()`, `logout()` |
| `FooterComponent` | – | `socialLink(testId)` | – |

Wszystkie akcje są asynchroniczne (`Promise`). Lokatory są polami lub getterami i nie wymagają `await`.

## Modele i helpery

| Eksport | Zawartość |
|---|---|
| `User`, `users` | `standard`, `lockedOut`, `problem` (hasło `secret_sauce`) |
| `Product`, `productNames` | `backpack`, `bikeLight`, `boltTShirt`, `fleeceJacket`, `onesie`, `redTShirt`; `allProductNames` to lista wszystkich |
| `CheckoutInfo`, `validCheckoutInfo` | Jan / Kowalski / 30-001 |
| `SortOption` (obiekt + typ) | `NameAscending: 'az'`, `NameDescending: 'za'`, `PriceAscending: 'lohi'`, `PriceDescending: 'hilo'` |
| `toSlug`, `toPrice`, `toPriceText` | jak w C#: slug do `data-test`, `"$29.99"` ↔ `29.99` |
| `skipKnownBug(until, reason)` | pomija test opisujący znany błąd aplikacji do podanej daty |
| `stubExternalSite(context, url)` | podstawia atrapę pod zewnętrzne adresy (odpowiednik `BaseTest.StubExternalSiteAsync`) |

## Uruchamianie

| Skrypt npm | Polecenie | Opis |
|---|---|---|
| `npm test` | `playwright test` | wszystkie testy |
| `npm run test:smoke` | `--grep @smoke` | tylko smoke |
| `npm run test:headed` | `SLOW_MO=500 --headed --workers=1` | po jednym teście, z opóźnieniem |
| `npm run test:debug` | `--debug` | Playwright Inspector |
| `npm run test:ui` | `--ui` | tryb UI: podgląd, watch, trace na żywo |
| `npm run report` | `show-report` | raport HTML z ostatniego uruchomienia |
| `npm run codegen` | `codegen https://www.saucedemo.com` | nagrywanie akcji i lokatorów |
| `npm run typecheck` | `tsc --noEmit` | sprawdzenie typów |
| `npm run lint` | `eslint .` | wykrywanie pominiętego `await` |
| `npm run install:browsers` | `playwright install --with-deps` | instalacja przeglądarek |

```bash
npx playwright test tests/cart.spec.ts              # jeden plik
npx playwright test -g "badge"                      # po fragmencie nazwy
npx playwright test --project=firefox               # jeden projekt (gdy BROWSERS go zawiera)
```

> Playwright nie ma flagi `--headless`. Żeby uruchomić bez okna, zmień `headless` w `playwright.config.ts`
> (np. na `!!process.env.CI`) albo uruchamiaj w trybie `--ui`.

### VS Code

Zadania z prefiksem `ts:`: `npm install`, `install browsers`, `test all`, `test smoke`, `test headed`,
`test UI mode`, `show report`, `codegen`, `typecheck`.
Do uruchamiania pojedynczych testów z edytora zalecane jest rozszerzenie *Playwright Test for VS Code*.

## Rozbudowa

### Nowa strona

```ts
import { BasePage } from './BasePage';
import { InventoryPage } from './InventoryPage';

export class ExamplePage extends BasePage {
  readonly relativeUrl = '/example.html';

  readonly name = this.testId('example-name');

  async back(): Promise<InventoryPage> {
    await this.testId('back-to-products').click();
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }
}
```

Jeśli strona ma być dostępna jako fixture, dodaj ją do typu `Pages` i do `base.extend` w `src/fixtures/test.ts`.

### Nowy test

```ts
import { test, expect } from '../src/fixtures/test';

test.describe('Example', () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  test('shows example', { tag: '@smoke' }, async ({ inventoryPage }) => {
    // ...
  });
});
```

- testy po zalogowaniu działają od razu, bo projekty przeglądarek mają `storageState`;
- test bez sesji: `test.use({ storageState: { cookies: [], origins: [] } })` na początku pliku;
- nazwy testów pisz po angielsku, jak w pozostałych plikach; tagi zaczynają się od `@`.
