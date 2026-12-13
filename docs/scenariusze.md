# Katalog scenariuszy testowych

20 wspólnych testów w obu wersjach oraz 7 testów szczegółów produktu, na razie tylko w C#. Pierwsza kolumna to obszar: kategoria NUnit w C# i `test.describe` w TS.
Testy oznaczone ★ to **smoke** (C#: `Category=smoke`, TS: `@smoke`).

Sesja: **zalogowany** oznacza start z zapisaną sesją na `/inventory.html`; **brak** oznacza start z pustym stanem na `/`.

## Login (`LoginTests.cs` / `login.spec.ts`), sesja: brak

| | C# | TS | Kroki | Oczekiwany wynik |
|---|---|---|---|---|
| ★ | `ValidUser_CanLogIn` | `valid user can log in` | logowanie jako `standard_user` | strona produktów, nagłówek „Products” |
| | `InvalidLogin_ShowsError` ×4 | `invalid login shows error: "<user>" / "<hasło>"` ×4 | logowanie z błędnymi danymi (tabela niżej) | komunikat błędu |
| | `Logout_ReturnsToLoginPage` | `logout returns to the login page` | logowanie → menu → Logout | strona logowania, widoczny przycisk Login |
| | `Inventory_WithoutLogin_RedirectsToLoginPage` | `inventory without login redirects to the login page` | wejście na `/inventory.html` bez sesji | przekierowanie na `/`, błąd zawiera „when you are logged in” |

Przypadki niepoprawnego logowania:

| Użytkownik | Hasło | Błąd zawiera |
|---|---|---|
| `locked_out_user` | `secret_sauce` | `this user has been locked out` |
| `standard_user` | `wrong_password` | `do not match any user` |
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
| | `ContinueShopping_ReturnsToInventory` | `continue shopping returns to the inventory` | koszyk → Continue Shopping | strona produktów |

## Checkout (`CheckoutTests.cs` / `checkout.spec.ts`), sesja: zalogowany

| | C# | TS | Kroki | Oczekiwany wynik |
|---|---|---|---|---|
| ★ | `User_CanCompleteCheckout` | `user can complete checkout` | Backpack → koszyk → Checkout → dane Jan/Kowalski/30-001 → Finish | podsumowanie: pozycja Backpack, subtotal `$29.99`, total `$32.39`; „Thank you for your order!” |
| | `IncompleteForm_ShowsValidationError` ×3 | `incomplete form shows validation error: <błąd>` ×3 | formularz z jednym pustym polem → Continue | komunikat walidacji (tabela niżej) |

| Imię | Nazwisko | Kod | Błąd zawiera |
|---|---|---|---|
| *(puste)* | Kowalski | 30-001 | `First Name is required` |
| Jan | *(puste)* | 30-001 | `Last Name is required` |
| Jan | Kowalski | *(puste)* | `Postal Code is required` |

## Product details (`ProductDetailsTests.cs`), sesja: zalogowany, **tylko C#**

Kategoria `product`. Wersja TypeScript nie ma jeszcze odpowiednika.

| | C# | Kroki | Oczekiwany wynik |
|---|---|---|---|
| ★ (tylko Backpack) | `ProductDetails_ShowSameNameAndPriceAsInventory` ×3 (Backpack, Bike Light, Bolt T-Shirt) | odczyt nazwy i ceny z listy → klik w nazwę | ta sama nazwa i cena na stronie szczegółów, opis niepusty |
| | `AddToCart_FromDetails_UpdatesBadgeAndButton` | szczegóły Backpack → Add to cart | licznik `1`, widoczny Remove, ukryty Add to cart |
| | `RemoveFromCart_FromDetails_ClearsBadge` | szczegóły → Add to cart → Remove | licznik ukryty, znów widoczny Add to cart |
| | `ProductAddedFromDetails_IsVisibleInCart` | szczegóły Bike Light → Add to cart → koszyk | 1 pozycja: Bike Light |
| | `BackToProducts_ReturnsToInventory` | szczegóły → Back to products | strona produktów, 6 produktów |

## Podsumowanie

| Obszar | C# | TS | Smoke |
|---|---|---|---|
| Login | 7 | 7 | 1 |
| Inventory | 5 | 5 | 1 |
| Cart | 4 | 4 | 1 |
| Checkout | 4 | 4 | 1 |
| Product details | 7 | – | 1 (tylko C#) |
| **Razem** | **27** | **20** | **5 / 4** |

W TS dochodzi jeszcze krok `log in once and save the session` z projektu `setup`.
W C# ten sam krok to `GlobalSetup`, który nie liczy się jako test.

## Elementy jeszcze nie pokryte testami

- użytkownik `problem_user` (zdefiniowany w `Users` / `users`, nieużywany);
- lokator `Tax` / `tax` na podsumowaniu zamówienia (zdefiniowany, nieweryfikowany);
- `BackToProducts` / `backToProducts` po złożeniu zamówienia;
- szczegóły produktu w wersji TS (C# ma je w `ProductDetailsTests`);
- reset stanu aplikacji z menu, linki w stopce.
