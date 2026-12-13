using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Components;

/// <summary>Element wspólny dla stron po zalogowaniu: nagłówek z koszykiem i menu.</summary>
public sealed class HeaderComponent(IPage page)
{
    public ILocator CartLink => page.Locator("[data-test='shopping-cart-link']");
    public ILocator CartBadge => page.Locator("[data-test='shopping-cart-badge']");

    public SideMenuComponent Menu { get; } = new(page);

    public async Task<CartPage> OpenCartAsync()
    {
        await CartLink.ClickAsync();
        var cart = new CartPage(page);
        await cart.ExpectLoadedAsync();
        return cart;
    }

    public Task<LoginPage> LogoutAsync() => Menu.LogoutAsync();
}
