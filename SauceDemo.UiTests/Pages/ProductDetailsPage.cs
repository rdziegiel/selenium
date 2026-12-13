using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Pages;

/// <summary>Szczegóły pojedynczego produktu (/inventory-item.html?id=...).</summary>
public sealed class ProductDetailsPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/inventory-item.html";

    public HeaderComponent Header { get; } = new(page);

    public ILocator Name => DataTest("inventory-item-name");
    public ILocator Description => DataTest("inventory-item-desc");
    public ILocator Price => DataTest("inventory-item-price");
    public ILocator AddToCartButton => DataTest("add-to-cart");
    public ILocator RemoveButton => DataTest("remove");

    public Task AddToCartAsync() => AddToCartButton.ClickAsync();

    public Task RemoveFromCartAsync() => RemoveButton.ClickAsync();

    public async Task<InventoryPage> BackToProductsAsync()
    {
        await DataTest("back-to-products").ClickAsync();
        var inventory = new InventoryPage(Page);
        await inventory.ExpectLoadedAsync();
        return inventory;
    }
}
