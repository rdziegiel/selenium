# Znane problemy i rzeczy do poprawy

## Błędy aplikacji wykryte przez testy

| Błąd | Kroki | Oczekiwane | Faktyczne | Test |
|---|---|---|---|---|
| Reset App State nie odświeża przycisków produktów | lista produktów → Add to cart przy produkcie → menu → Reset App State | licznik koszyka znika, przycisk wraca do „Add to cart” | licznik znika, ale przycisk dalej pokazuje „Remove”; poprawny stan dopiero po przeładowaniu strony | `SideMenuTests.ResetAppState_RestoresAddToCartButtons` i `reset app state restores add to cart buttons` w `side-menu.spec.ts` (`known-bug`, pominięte do 2027-03-31, potem uruchomią się ponownie) |
| Zamówienie z pustym koszykiem | pusty koszyk → Checkout → dane → Finish | nie da się zamówić (test zakłada nieaktywny przycisk Checkout) | zamówienie na `$0` przechodzi do „Thank you for your order!” | `CheckoutTests.EmptyCart_CannotBeCheckedOut` / `empty cart cannot be checked out` w `checkout.spec.ts` (`known-bug`, pominięte do 2027-03-31) |
| Same spacje w danych klienta | formularz zamówienia z polem zawierającym tylko spacje → Continue | komunikat „… is required” | formularz przechodzi dalej | `CheckoutTests.WhitespaceOnlyField_ShowsValidationError` / `whitespace-only field shows validation error` w `checkout.spec.ts` (`known-bug`, pominięte do 2027-03-31) |
| Pomijanie kroków zamówienia | produkt w koszyku → wejście wprost na `/checkout-step-two.html` lub `/checkout-complete.html` | przekierowanie do wcześniejszego kroku | podsumowanie bez danych klienta, a nawet potwierdzenie bez złożenia zamówienia | `CheckoutTests.CheckoutStep_CannotBeOpenedDirectly` / `checkout step cannot be opened directly` w `checkout.spec.ts` (`known-bug`, pominięte do 2027-03-31) |
| Nieistniejący produkt w koszyku | `/inventory-item.html?id=999` → Add to cart | brak możliwości dodania | „ITEM NOT FOUND” z ceną `$√-1` da się dodać: licznik pokazuje 1, a lista w koszyku jest pusta | `ProductDetailsTests.UnknownProduct_CannotBeAddedToCart` / `unknown product cannot be added to the cart` w `product-details.spec.ts` (`known-bug`, pominięte do 2027-03-31) |
| Menu boczne otwarte za wcześnie zostaje niewidoczne | wejście na stronę (albo zamknięcie menu) → w ciągu ok. 0,5 s klik w przycisk menu | menu się wysuwa | panel ma jednocześnie `aria-hidden="false"` i `hidden="true"`: menu „otwarte”, ale niewidoczne, linki nie do kliknięcia aż do przeładowania; spóźnione `hidden` z animacji zamykania nadpisuje otwarcie | obejście w `SideMenuComponent.OpenAsync` (C#) i `SideMenuComponent.open()` (TS): najpierw czekają na ukryty panel; wcześniej losowo padały `About_OpensSauceLabsWebsite` i `LazyLoad_LoadsMoreProducts_OnScroll` na wolniejszych maszynach CI |

Uwaga: aplikacja wysyła telemetrię do `events.backtrace.io` z tokenem-zaślepką, co daje w konsoli przeglądarki błędy HTTP 401.
To nie jest błąd testowanej aplikacji. Testy wydajnościowe liczą błędy HTTP tylko dla domeny aplikacji.

## Konfiguracja i kod frameworka

Uwagi znalezione podczas przeglądu konfiguracji. Żadna nie blokuje lokalnego uruchomienia,
ale warto o nich wiedzieć.

## 1. Tryb z widocznym oknem jest domyślny lokalnie

- C#: `.runsettings` ma `Headless=false` i `SlowMo=300`, więc lokalnie każde uruchomienie otwiera okna i jest spowolnione.
- TS: `headless: !!process.env.CI`, czyli lokalnie okno, w CI bez okien.

W CI problem jest rozwiązany: workflow C# nadpisuje opcje parametrami `Headless=true SlowMo=0`, a TS ustawia `CI=true`.
Lokalnie szybsze uruchomienie bez okien: `dotnet test -- Playwright.LaunchOptions.Headless=true Playwright.LaunchOptions.SlowMo=0`.

README w katalogu głównym podaje `-- Playwright.LaunchOptions.Headless=false` jako sposób na „widoczne okno”,
czyli opisuje stan sprzed zmiany `.runsettings`.

## 2. Sesja jest zawsze tworzona w Chromium

`GlobalSetup` (C#) i projekt `setup` (TS) logują się zawsze w Chromium, także gdy testy idą w Firefoksie lub WebKicie.
Dla Sauce Demo to nie przeszkadza, bo sesja to cookie i localStorage niezależne od przeglądarki.
Przy aplikacji z sesją zależną od przeglądarki trzeba by tworzyć stan osobno dla każdej z nich.

## 3. `BROWSERS` z literówką uruchamiał zero testów (TS) – rozwiązane

Nieznane nazwy były po cichu odfiltrowywane, więc `BROWSERS=chrome` uruchamiał tylko projekt `setup`.
Teraz nieznana nazwa albo pusta lista przerywa uruchomienie z błędem (`parseBrowsers` w `playwright.config.ts`).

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
