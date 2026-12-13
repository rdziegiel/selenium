using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Performance;

/// <summary>
/// Scenariusze wirtualnych użytkowników. Korzystają z tych samych Page Objectów co testy funkcjonalne,
/// więc każdy krok kończy się dopiero, gdy strona jest naprawdę gotowa (asercje z ponawianiem).
/// Nazwy kroków są numerowane, żeby raport zachował ich kolejność.
/// </summary>
public static class UserJourneys
{
    /// <summary>Pełna ścieżka zakupu: logowanie → 2 produkty → koszyk → zamówienie → wylogowanie.</summary>
    public static async Task PurchaseAsync(VirtualUser user)
    {
        var login = new LoginPage(user.Page);
        await user.MeasureAsync("01 Open login page", () => login.OpenAsync());
        await user.CaptureNavigationTimingAsync();
        await user.ThinkAsync();

        var inventory = await user.MeasureAsync("02 Log in", async () =>
        {
            var page = await login.LoginAsAsync(Users.Standard);
            await Assertions.Expect(page.Items).ToHaveCountAsync(6);
            return page;
        });
        await user.ThinkAsync();

        await user.MeasureAsync("03 Add 2 products to cart", async () =>
        {
            await inventory.AddToCartAsync(ProductNames.Backpack);
            await inventory.AddToCartAsync(ProductNames.BikeLight);
            await Assertions.Expect(inventory.Header.CartBadge).ToHaveTextAsync("2");
        });
        await user.ThinkAsync();

        var cart = await user.MeasureAsync("04 Open cart", () => inventory.Header.OpenCartAsync());
        await user.ThinkAsync();

        var information = await user.MeasureAsync("05 Start checkout", () => cart.CheckoutAsync());
        await user.ThinkAsync();

        var overview = await user.MeasureAsync("06 Submit checkout information",
            () => information.ContinueAsync(CheckoutInfo.Valid));
        await user.ThinkAsync();

        await user.MeasureAsync("07 Finish order", async () =>
        {
            var complete = await overview.FinishAsync();
            await Assertions.Expect(complete.Header).ToHaveTextAsync("Thank you for your order!");
        });
        await user.ThinkAsync();

        // Nagłówek z menu jest na każdej stronie po zalogowaniu, także na potwierdzeniu zamówienia.
        await user.MeasureAsync("08 Log out", () => new HeaderComponent(user.Page).LogoutAsync());
    }

    /// <summary>Tylko wejście na stronę startową - do testu nagłego skoku ruchu.</summary>
    public static async Task OpenLoginPageAsync(VirtualUser user)
    {
        var login = new LoginPage(user.Page);
        await user.MeasureAsync("01 Open login page", async () =>
        {
            await login.OpenAsync();
            await Assertions.Expect(login.LoginButton).ToBeVisibleAsync();
        });
        await user.CaptureNavigationTimingAsync();
    }
}
