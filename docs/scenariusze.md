# Katalog scenariuszy testowych

107 testów, te same w obu wersjach (99 aktywnych i 8 opisujących znane błędy aplikacji). Pierwsza kolumna to obszar: kategoria NUnit w C# i `test.describe` w TS.
Testy oznaczone ★ to **smoke** (C#: `Category=smoke`, TS: `@smoke`).

Sesja: **zalogowany** oznacza start z zapisaną sesją na `/inventory.html`; **brak** oznacza start z pustym stanem na `/`.

## Login (`LoginTests.cs` / `login.spec.ts`), sesja: brak

| | C# | TS | Kroki | Oczekiwany wynik |
|---|---|---|---|---|
| ★ | `ValidUser_CanLogIn` | `valid user can log in` | logowanie jako `standard_user` | strona produktów, nagłówek „Products” |
| | `InvalidLogin_ShowsError` ×7 | `invalid login shows error: "<user>" / "<hasło>"` ×7 | logowanie z błędnymi danymi (tabela niżej) | komunikat błędu |
| | `Logout_ReturnsToLoginPage` | `logout returns to the login page` | logowanie → menu → Logout | strona logowania, widoczny przycisk Login |
| | `Page_WithoutLogin_RedirectsToLoginPage` ×9 | `page without login redirects to the login page: <adres>` ×9 | wejście bez sesji na listę, szczegóły, koszyk, 3 strony checkoutu i 3 strony Dynamic Catalog | przekierowanie na `/`, błąd „You can only access '<adres>' when you are logged in” |
| | `GoingBack_AfterLogout_DoesNotRestoreAccess` | `going back after logout does not restore access` | logowanie → Logout → „wstecz” w przeglądarce | strona logowania z błędem, brak produktów |

Przypadki niepoprawnego logowania:

| Użytkownik | Hasło | Błąd zawiera |
|---|---|---|
| `locked_out_user` | `secret_sauce` | `this user has been locked out` |
| `standard_user` | `wrong_password` | `do not match any user` |
| `standard_user` ze spacjami na początku i końcu | `secret_sauce` | `do not match any user` |
| `STANDARD_USER` | `secret_sauce` | `do not match any user` |
| `standard_user` | `SECRET_SAUCE` | `do not match any user` |
| *(puste)* | `secret_sauce` | `Username is required` |
| `standard_user` | *(puste)* | `Password is required` |

## Inventory (`InventoryTests.cs` / `inventory.spec.ts`), sesja: zalogowany

| | C# | TS | Kroki | Oczekiwany wynik |
|---|---|---|---|---|
| ★ | `Inventory_ShowsAllProducts` | `shows all products` | – | tytuł „Products”, 6 produktów |
| | `SortByName_OrdersProducts` ×2 (`NameAscending`, `NameDescending`) | `sort by name (az / za) orders products` | odczyt nazw → sortowanie w UI | kolejność nazw zgodna z sortowaniem po kodach znaków (rosnąco / malejąco) |
| | `SortByPrice_OrdersProducts` ×2 (`PriceAscending`, `PriceDescending`) | `sort by price (lohi / hilo) orders products` | odczyt cen → sortowanie w UI | ceny posortowane liczbowo, format `$0.00` |

Oczekiwana kolejność jest liczona z danych odczytanych ze strony, a nie zapisana na sztywno.
Test nie zależy więc od zmian asortymentu, tylko od poprawności sortowania.

## Cart (`CartTests.cs` / `cart.spec.ts`), sesja: zalogowany

| | C# | TS | Kroki | Oczekiwany wynik |
|---|---|---|---|---|
| ★ | `AddedProducts_AreVisibleInCart` | `added products are visible in the cart` | dodaj Backpack i Bike Light → koszyk | 2 pozycje, obie widoczne |
| | `CartBadge_ReflectsAddingAndRemovingProducts` | `cart badge reflects adding and removing products` | dodaj Backpack, dodaj Bolt T-Shirt, usuń oba | licznik 1 → 2 → 1 → ukryty |
| | `RemovingProductInCart_UpdatesList` | `removing a product in the cart updates the list` | dodaj 2 produkty → koszyk → usuń Backpack | 1 pozycja, brak Backpack |
| | `CartBadgeAndButtons_SurvivePageReload` | `cart badge and buttons survive a page reload` | dodaj Backpack → odśwież listę | licznik `1`, widoczny Remove |
| | `CartContents_SurvivePageReload` | `cart contents survive a page reload` | dodaj 2 produkty → koszyk → odśwież | te same 2 pozycje |
| | `CartContents_SurviveLoggingOutAndBackIn` | `cart contents survive logging out and back in` | dodaj Backpack → Logout → logowanie | licznik `1`, Backpack w koszyku |
| | `ProductAddedInInventory_CanBeRemovedInDetails` | `product added in the inventory can be removed in details` | dodaj Backpack na liście → szczegóły | widoczny Remove, ukryty Add to cart |
| | `ProductRemovedInDetails_CanBeAddedAgainInInventory` | `product removed in details can be added again in the inventory` | dodaj na liście → Remove w szczegółach → powrót | widoczny Add to cart, licznik ukryty |
| | `ContinueShopping_ReturnsToInventory` | `continue shopping returns to the inventory` | koszyk → Continue Shopping | strona produktów |

## Checkout (`CheckoutTests.cs` / `checkout.spec.ts`), sesja: zalogowany

| | C# | TS | Kroki | Oczekiwany wynik |
|---|---|---|---|---|
| ★ | `User_CanCompleteCheckout` | `user can complete checkout` | Backpack → koszyk → Checkout → dane Jan/Kowalski/30-001 → Finish | podsumowanie: pozycja Backpack, subtotal `$29.99`, podatek `$2.40`, total `$32.39`; „Thank you for your order!” |
| | `Totals_MatchProductsInCart` ×3 | `totals match the products in the cart: <koszyk>` ×3 | zakup 1, 3 i wszystkich 6 produktów | suma cen z listy, podatek 8% zaokrąglony do centa, total = suma + podatek |
| | `Totals_ExcludeProductRemovedFromCart` | `totals exclude a product removed from the cart` | dodaj Backpack i Bike Light → usuń Backpack w koszyku → Checkout | pozycja i kwoty tylko dla Bike Light |
| | `IncompleteForm_ShowsValidationError` ×3 | `incomplete form shows validation error: <błąd>` ×3 | formularz z jednym pustym polem → Continue | komunikat walidacji (tabela niżej) |
| | `UnusualCustomerData_IsAccepted` ×2 | `unusual customer data is accepted: <dane>` ×2 | polskie znaki, apostrof i znaczniki HTML; wartości po 500 znaków | przejście do podsumowania |
| | `CorrectedForm_CanBeSubmittedAfterValidationError` | `corrected form can be submitted after a validation error` | pusty formularz → błąd → poprawne dane → Continue | przejście do podsumowania |
| | `GoingBack_AfterOrder_DoesNotRestoreCart` | `going back after an order does not restore the cart` | zakup → „wstecz” w przeglądarce | podsumowanie bez produktów, licznik ukryty |
| | `WhitespaceOnlyField_ShowsValidationError` ×3 | `whitespace-only field shows validation error: <pole>` ×3 | jedno pole z samymi spacjami → Continue | **pominięty: błąd aplikacji**, zob. [znane-problemy.md](znane-problemy.md); oczekiwany komunikat walidacji |
| | `EmptyCart_CannotBeCheckedOut` | `empty cart cannot be checked out` | pusty koszyk | **pominięty: błąd aplikacji**, zob. [znane-problemy.md](znane-problemy.md); oczekiwany nieaktywny przycisk Checkout |
| | `CheckoutStep_CannotBeOpenedDirectly` ×2 | `checkout step cannot be opened directly: <adres>` ×2 | produkt w koszyku → wejście wprost na podsumowanie lub potwierdzenie | **pominięty: błąd aplikacji**, zob. [znane-problemy.md](znane-problemy.md); oczekiwane przekierowanie |

| Imię | Nazwisko | Kod | Błąd zawiera |
|---|---|---|---|
| *(puste)* | Kowalski | 30-001 | `First Name is required` |
| Jan | *(puste)* | 30-001 | `Last Name is required` |
| Jan | Kowalski | *(puste)* | `Postal Code is required` |

## Product details (`ProductDetailsTests.cs` / `product-details.spec.ts`), sesja: zalogowany

| | C# | TS | Kroki | Oczekiwany wynik |
|---|---|---|---|---|
| ★ (Backpack) | `ProductDetails_ShowSameNameAndPriceAsInventory` ×3 (Backpack, Bike Light, Bolt T-Shirt) | `details show the same name and price as the inventory: <produkt>` ×3 | odczyt nazwy i ceny z listy → klik w nazwę | ta sama nazwa i cena na stronie szczegółów, opis niepusty |
| | `AddToCart_FromDetails_UpdatesBadgeAndButton` | `adding to the cart from details updates badge and button` | szczegóły Backpack → Add to cart | licznik `1`, widoczny Remove, ukryty Add to cart |
| | `RemoveFromCart_FromDetails_ClearsBadge` | `removing from the cart from details clears the badge` | szczegóły → Add to cart → Remove | licznik ukryty, znów widoczny Add to cart |
| | `ProductAddedFromDetails_IsVisibleInCart` | `product added from details is visible in the cart` | szczegóły Bike Light → Add to cart → koszyk | 1 pozycja: Bike Light |
| | `UnknownProduct_ShowsItemNotFound` ×3 | `unknown product shows "item not found": "<parametry>"` ×3 | adres z `?id=999`, `?id=abc` i bez `id` | „ITEM NOT FOUND”, licznik ukryty |
| | `UnknownProduct_CannotBeAddedToCart` | `unknown product cannot be added to the cart` | adres z `?id=999` | **pominięty: błąd aplikacji**, zob. [znane-problemy.md](znane-problemy.md); oczekiwany brak Add to cart |
| | `BackToProducts_ReturnsToInventory` | `back to products returns to the inventory` | szczegóły → Back to products | strona produktów, 6 produktów |

## Przyciski aplikacji (C#: `Category=buttons`, TS: `@buttons`)

Zestaw sprawdza każdy przycisk i link w aplikacji. Uruchomienie: `dotnet test --filter "Category=buttons"`
albo `npx playwright test --grep @buttons`
(45 testów: 44 aktywne + 1 znany błąd). Linki do zewnętrznych serwisów są przechwytywane i podmieniane atrapą
(C#: `BaseTest.StubExternalSiteAsync`, TS: `stubExternalSite`), więc test sprawdza działanie przycisku, a nie dostępność cudzej strony.

| Strona / obszar | Przycisk | C# | TS | Sprawdza |
|---|---|---|---|---|
| Logowanie | Login | `LoginTests` (istniejące) | `login.spec.ts` | logowanie, błędy |
| Logowanie | X przy błędzie | `ErrorCloseButton_HidesError` | `error close button hides the error` | komunikat znika |
| Menu | Open Menu | `OpenMenu_ShowsAllMenuItems` ★ | `open menu shows all menu items` | panel otwarty, widoczne wszystkie pozycje |
| Menu | Close Menu (X) | `CloseMenu_HidesMenu` | `close menu hides the menu` | panel zamknięty |
| Menu | All Items | `AllItems_FromCart_ReturnsToInventory` | `all items from the cart returns to the inventory` | z koszyka na listę produktów |
| Menu | Dynamic Catalog | `DynamicCatalog_TogglesSubmenu` | `dynamic catalog toggles the submenu` | rozwija i zwija podmenu (`aria-expanded`) |
| Menu → Dynamic Catalog | Lazy Load | `LazyLoad_LoadsMoreProducts_OnScroll` | `lazy load loads more products on scroll` | strona otwiera się, przewinięcie doładowuje produkty |
| Menu → Dynamic Catalog | Spinner | `Spinner_ShowsAllProducts_AfterLoading` | `spinner shows all products after loading` | po ładowaniu 6 produktów |
| Menu → Dynamic Catalog | Slider | `Slider_HasDotForEveryProduct` | `slider has a dot for every product` | karuzela z 6 kropkami |
| Slider | kropki 0–5 | `SliderDot_ShowsSelectedProduct` ×6 | `slider dot shows the selected product: <indeks>` ×6 | kliknięta kropka pokazuje swój produkt |
| Menu | About | `About_OpensSauceLabsWebsite` | `about opens the Sauce Labs website` | przejście na https://saucelabs.com/ |
| Menu | Logout | `LoginTests.Logout_ReturnsToLoginPage` (istniejący) | `logout returns to the login page` | powrót do logowania |
| Menu | Reset App State | `ResetAppState_ClearsCartBadge` | `reset app state clears the cart badge` | licznik koszyka znika |
| Menu | Reset App State | `ResetAppState_RestoresAddToCartButtons` | `reset app state restores add to cart buttons` | **pominięty: błąd aplikacji**, zob. [znane-problemy.md](znane-problemy.md) |
| Lista produktów | Add to cart / Remove ×6 | `AddToCartAndRemove_ToggleButtonAndBadge` ×6 | `add to cart and remove toggle button and badge: <produkt>` ×6 | zamiana przycisku, licznik 1 → brak |
| Lista produktów | nazwa produktu ×6 | `ProductName_OpensProductDetails` ×6 | `product name opens product details: <produkt>` ×6 | szczegóły właściwego produktu |
| Lista produktów | obrazek produktu ×6 | `ProductImage_OpensProductDetails` ×6 | `product image opens product details: <produkt>` ×6 | szczegóły właściwego produktu |
| Lista produktów | wszystkie Add to cart | `AllProducts_CanBeAddedToCart` ★ | `all products can be added to the cart` | licznik 6, 6 pozycji w koszyku |
| Lista produktów | sortowanie (4 opcje) | `InventoryTests` (istniejące) | `inventory.spec.ts` | kolejność nazw i cen |
| Nagłówek | ikona koszyka | `CartTests` (istniejące) | `cart.spec.ts` | otwiera koszyk |
| Szczegóły | Add to cart, Remove, Back to products | `ProductDetailsTests` (istniejące) | `product-details.spec.ts` | licznik, przyciski, powrót |
| Koszyk | nazwa produktu | `ProductName_InCart_OpensProductDetails` | `product name in the cart opens product details` | szczegóły produktu z przyciskiem Remove |
| Koszyk | Remove, Continue Shopping, Checkout | `CartTests` / `CheckoutTests` (istniejące) | `cart.spec.ts` / `checkout.spec.ts` | – |
| Checkout: dane | Continue | `CheckoutTests` (istniejące) | `checkout.spec.ts` | przejście dalej, walidacja |
| Checkout: dane | X przy błędzie | `ErrorCloseButton_HidesValidationError` | `error close button hides the validation error` | komunikat znika |
| Checkout: dane | Cancel | `CancelOnInformation_ReturnsToCart` | `cancel on information returns to the cart` | powrót do koszyka z produktem |
| Checkout: podsumowanie | Cancel | `CancelOnOverview_ReturnsToInventory_AndKeepsCart` | `cancel on overview returns to the inventory and keeps the cart` | lista produktów, koszyk zachowany |
| Checkout: podsumowanie | Finish | `User_CanCompleteCheckout` (istniejący) | `user can complete checkout` | potwierdzenie zamówienia |
| Potwierdzenie | Generate PDF order | `GeneratePdfOrder_DownloadsPdfReceipt` | `generate PDF order downloads a PDF receipt` | pobrany plik `swag-labs-order-*.pdf`, nagłówek `%PDF-` |
| Potwierdzenie | Back Home | `BackHome_AfterOrder_ReturnsToInventoryWithEmptyCart` | `back home after an order returns to the inventory with an empty cart` | lista produktów, pusty koszyk |
| Stopka | X, Facebook, LinkedIn | `SocialLink_OpensProfileInNewTab` ×3 | `social link opens profile in a new tab: <link>` ×3 | właściwy adres w nowej karcie, `rel=noreferrer` |

## Podsumowanie

| Obszar | C# | TS | Smoke |
|---|---|---|---|
| Login | 19 | 19 | 1 |
| Inventory | 5 | 5 | 1 |
| Cart | 9 | 9 | 1 |
| Checkout | 18 (6 pominiętych) | 18 (6 pominiętych) | 1 |
| Product details | 11 (1 pominięty) | 11 (1 pominięty) | 1 |
| Przyciski (`buttons`) | 45 (1 pominięty) | 45 (1 pominięty) | 2 |
| **Razem** | **107** (8 pominiętych) | **107** (8 pominiętych) | **7** |

W TS dochodzi jeszcze krok `log in once and save the session` z projektu `setup`.
W C# ten sam krok to `GlobalSetup`, który nie liczy się jako test.

## Elementy jeszcze nie pokryte testami

- użytkownik `problem_user` (zdefiniowany w `Users` / `users`, nieużywany);
- testy wydajnościowe w wersji TS (są tylko w C#, zob. [wydajnosc.md](wydajnosc.md)).
