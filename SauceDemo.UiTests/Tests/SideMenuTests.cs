using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

using System.Text.RegularExpressions;

namespace SauceDemo.UiTests.Tests;

[TestFixture, Category("menu"), Category("buttons")]
public class SideMenuTests : AuthenticatedTest
{
    private SideMenuComponent Menu => Inventory.Header.Menu;

    [Test, Category("smoke")]
    public async Task OpenMenu_ShowsAllMenuItems()
    {
        await Menu.OpenAsync();

        await Expect(Menu.Panel).ToHaveAttributeAsync("aria-hidden", "false");
        await Expect(Menu.AllItemsLink).ToBeVisibleAsync();
        await Expect(Menu.DynamicCatalogLink).ToBeVisibleAsync();
        await Expect(Menu.AboutLink).ToBeVisibleAsync();
        await Expect(Menu.LogoutLink).ToBeVisibleAsync();
        await Expect(Menu.ResetAppStateLink).ToBeVisibleAsync();
        await Expect(Menu.CloseButton).ToBeVisibleAsync();
    }

    [Test]
    public async Task CloseMenu_HidesMenu()
    {
        await Menu.OpenAsync();

        await Menu.CloseAsync();

        await Expect(Menu.Panel).ToHaveAttributeAsync("aria-hidden", "true");
        await Expect(Menu.LogoutLink).ToBeHiddenAsync();
    }

    [Test]
    public async Task AllItems_FromCart_ReturnsToInventory()
    {
        var cart = await Inventory.Header.OpenCartAsync();

        var inventory = await cart.Header.Menu.GoToAllItemsAsync();

        await Expect(inventory.Title).ToHaveTextAsync("Products");
    }

    [Test]
    public async Task DynamicCatalog_TogglesSubmenu()
    {
        await Menu.ToggleDynamicCatalogAsync();

        await Expect(Menu.DynamicCatalogLink).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Menu.LazyLoadLink).ToBeVisibleAsync();
        await Expect(Menu.SpinnerLink).ToBeVisibleAsync();
        await Expect(Menu.SliderLink).ToBeVisibleAsync();

        await Menu.ToggleDynamicCatalogAsync();

        await Expect(Menu.DynamicCatalogLink).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(Menu.DynamicCatalogSubmenu).ToBeHiddenAsync();
    }

    [Test]
    public async Task About_OpensSauceLabsWebsite()
    {
        await StubExternalSiteAsync(new Regex(@"^https://saucelabs\.com/"));

        await Menu.ClickAboutAsync();

        await Expect(Page).ToHaveURLAsync("https://saucelabs.com/");
    }

    [Test]
    public async Task ResetAppState_ClearsCartBadge()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        await Inventory.AddToCartAsync(ProductNames.BikeLight);
        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync("2");

        await Menu.ResetAppStateAsync();

        await Expect(Inventory.Header.CartBadge).ToBeHiddenAsync();
    }

    // Błąd aplikacji (stan na 2026-12-13): po "Reset App State" przyciski produktów nadal pokazują "Remove",
    // choć koszyk jest pusty. Poprawny stan ("Add to cart") pojawia się dopiero po przeładowaniu strony.
    // Test opisuje oczekiwane zachowanie; po dacie z Until uruchomi się znowu i pokaże, czy błąd naprawiono.
    [Test, Category("known-bug")]
    [Ignore("Błąd aplikacji: Reset App State nie przywraca przycisków 'Add to cart' bez przeładowania strony",
        Until = "2027-03-31")]
    public async Task ResetAppState_RestoresAddToCartButtons()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);

        await Menu.ResetAppStateAsync();

        await Expect(Inventory.AddToCartButton(ProductNames.Backpack)).ToBeVisibleAsync();
        await Expect(Inventory.RemoveButton(ProductNames.Backpack)).ToBeHiddenAsync();
    }
}
