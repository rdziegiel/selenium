using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Tests;

[TestFixture, Category("product")]
public class ProductDetailsTests : AuthenticatedTest
{
    [TestCase(ProductNames.Backpack, Category = "smoke")]
    [TestCase(ProductNames.BikeLight)]
    [TestCase(ProductNames.BoltTShirt)]
    public async Task ProductDetails_ShowSameNameAndPriceAsInventory(string productName)
    {
        var product = (await Inventory.GetProductsAsync()).Single(p => p.Name == productName);

        var details = await Inventory.OpenProductAsync(productName);

        await Expect(details.Name).ToHaveTextAsync(product.Name);
        await Expect(details.Price).ToHaveTextAsync(product.Price.ToPriceText());
        await Expect(details.Description).Not.ToBeEmptyAsync();
    }

    [Test]
    public async Task AddToCart_FromDetails_UpdatesBadgeAndButton()
    {
        var details = await Inventory.OpenProductAsync(ProductNames.Backpack);

        await details.AddToCartAsync();

        await Expect(details.Header.CartBadge).ToHaveTextAsync("1");
        await Expect(details.RemoveButton).ToBeVisibleAsync();
        await Expect(details.AddToCartButton).ToBeHiddenAsync();
    }

    [Test]
    public async Task RemoveFromCart_FromDetails_ClearsBadge()
    {
        var details = await Inventory.OpenProductAsync(ProductNames.Backpack);
        await details.AddToCartAsync();

        await details.RemoveFromCartAsync();

        await Expect(details.Header.CartBadge).ToBeHiddenAsync();
        await Expect(details.AddToCartButton).ToBeVisibleAsync();
    }

    [Test]
    public async Task ProductAddedFromDetails_IsVisibleInCart()
    {
        var details = await Inventory.OpenProductAsync(ProductNames.BikeLight);
        await details.AddToCartAsync();

        var cart = await details.Header.OpenCartAsync();

        await Expect(cart.Items).ToHaveCountAsync(1);
        await Expect(cart.Item(ProductNames.BikeLight)).ToBeVisibleAsync();
    }

    [TestCase("?id=999")]
    [TestCase("?id=abc")]
    [TestCase("")]
    public async Task UnknownProduct_ShowsItemNotFound(string query)
    {
        var details = new ProductDetailsPage(Page);

        await Page.GotoAsync($"{details.RelativeUrl}{query}");

        await Expect(details.Name).ToHaveTextAsync("ITEM NOT FOUND");
        await Expect(details.Header.CartBadge).ToBeHiddenAsync();
    }

    [Test, Category("known-bug")]
    [Ignore("Błąd aplikacji: nieistniejący produkt można dodać do koszyka (cena \"$√-1\", licznik 1, pusta lista)", Until = "2027-03-31")]
    public async Task UnknownProduct_CannotBeAddedToCart()
    {
        var details = new ProductDetailsPage(Page);

        await Page.GotoAsync($"{details.RelativeUrl}?id=999");

        await Expect(details.Name).ToHaveTextAsync("ITEM NOT FOUND"); // strona już wyrenderowana
        await Expect(details.AddToCartButton).ToBeHiddenAsync();
    }

    [Test]
    public async Task BackToProducts_ReturnsToInventory()
    {
        var details = await Inventory.OpenProductAsync(ProductNames.Backpack);

        var inventory = await details.BackToProductsAsync();

        await Expect(inventory.Title).ToHaveTextAsync("Products");
        await Expect(inventory.Items).ToHaveCountAsync(6);
    }
}
