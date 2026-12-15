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

public sealed class CartPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/cart.html";

    public HeaderComponent Header { get; } = new(page);

    public ILocator Items => DataTest("inventory-item");
    public ILocator ItemNames => DataTest("inventory-item-name");
    public ILocator CheckoutButton => DataTest("checkout");

    public ILocator Item(string productName) => Items.Filter(new() { HasText = productName });

    /// <summary>Klika nazwę produktu w koszyku i zwraca stronę jego szczegółów.</summary>
    public async Task<ProductDetailsPage> OpenProductAsync(string productName)
    {
        await ItemNames.GetByText(productName, new() { Exact = true }).ClickAsync();
        var details = new ProductDetailsPage(Page);
        await details.ExpectLoadedAsync();
        return details;
    }

    public Task RemoveAsync(string productName) =>
        DataTest($"remove-{productName.ToSlug()}").ClickAsync();

    public async Task<CheckoutInformationPage> CheckoutAsync()
    {
        await CheckoutButton.ClickAsync();
        var next = new CheckoutInformationPage(Page);
        await next.ExpectLoadedAsync();
        return next;
    }

    public async Task<InventoryPage> ContinueShoppingAsync()
    {
        await DataTest("continue-shopping").ClickAsync();
        var inventory = new InventoryPage(Page);
        await inventory.ExpectLoadedAsync();
        return inventory;
    }
}
