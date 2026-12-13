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

public sealed class InventoryPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/inventory.html";

    public HeaderComponent Header { get; } = new(page);
    public FooterComponent Footer { get; } = new(page);

    public ILocator Title => DataTest("title");
    public ILocator Items => DataTest("inventory-item");
    public ILocator ItemNames => DataTest("inventory-item-name");
    public ILocator ItemPrices => DataTest("inventory-item-price");
    private ILocator SortDropdown => DataTest("product-sort-container");

    public ILocator Item(string productName) =>
        Items.Filter(new() { Has = Page.GetByText(productName, new() { Exact = true }) });

    public ILocator AddToCartButton(string productName) => DataTest($"add-to-cart-{productName.ToSlug()}");
    public ILocator RemoveButton(string productName) => DataTest($"remove-{productName.ToSlug()}");

    /// <summary>Klika obrazek produktu (drugi link do szczegółów, obok nazwy).</summary>
    public async Task<ProductDetailsPage> OpenProductByImageAsync(string productName)
    {
        await Item(productName).Locator("[data-test$='-img-link']").ClickAsync();
        var details = new ProductDetailsPage(Page);
        await details.ExpectLoadedAsync();
        return details;
    }

    public Task AddToCartAsync(string productName) => AddToCartButton(productName).ClickAsync();

    public Task RemoveFromCartAsync(string productName) => RemoveButton(productName).ClickAsync();

    public Task SortByAsync(SortOption option) =>
        SortDropdown.SelectOptionAsync(option.ToValue());

    /// <summary>Klika nazwę produktu i zwraca stronę jego szczegółów.</summary>
    public async Task<ProductDetailsPage> OpenProductAsync(string productName)
    {
        await ItemNames.GetByText(productName, new() { Exact = true }).ClickAsync();
        var details = new ProductDetailsPage(Page);
        await details.ExpectLoadedAsync();
        return details;
    }

    public async Task<IReadOnlyList<Product>> GetProductsAsync()
    {
        await Items.First.WaitForAsync();
        var names = await ItemNames.AllInnerTextsAsync();
        var prices = await ItemPrices.AllInnerTextsAsync();
        return names.Zip(prices, (name, price) => new Product(name, price.ToPrice())).ToList();
    }
}
