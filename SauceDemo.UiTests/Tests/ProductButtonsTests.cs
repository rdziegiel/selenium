using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;

namespace SauceDemo.UiTests.Tests;

/// <summary>Przyciski i linki każdego produktu na liście: Add to cart / Remove, nazwa, obrazek.</summary>
[TestFixture, Category("inventory"), Category("buttons")]
public class ProductButtonsTests : AuthenticatedTest
{
    private static readonly string[] AllProducts = ProductNames.All;

    [TestCaseSource(nameof(AllProducts))]
    public async Task AddToCartAndRemove_ToggleButtonAndBadge(string productName)
    {
        await Inventory.AddToCartAsync(productName);

        await Expect(Inventory.RemoveButton(productName)).ToBeVisibleAsync();
        await Expect(Inventory.AddToCartButton(productName)).ToBeHiddenAsync();
        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync("1");

        await Inventory.RemoveFromCartAsync(productName);

        await Expect(Inventory.AddToCartButton(productName)).ToBeVisibleAsync();
        await Expect(Inventory.RemoveButton(productName)).ToBeHiddenAsync();
        await Expect(Inventory.Header.CartBadge).ToBeHiddenAsync();
    }

    [TestCaseSource(nameof(AllProducts))]
    public async Task ProductName_OpensProductDetails(string productName)
    {
        var details = await Inventory.OpenProductAsync(productName);

        await Expect(details.Name).ToHaveTextAsync(productName);
    }

    [TestCaseSource(nameof(AllProducts))]
    public async Task ProductImage_OpensProductDetails(string productName)
    {
        var details = await Inventory.OpenProductByImageAsync(productName);

        await Expect(details.Name).ToHaveTextAsync(productName);
    }

    [Test, Category("smoke")]
    public async Task AllProducts_CanBeAddedToCart()
    {
        foreach (var productName in AllProducts)
        {
            await Inventory.AddToCartAsync(productName);
        }

        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync(AllProducts.Length.ToString());

        var cart = await Inventory.Header.OpenCartAsync();

        await Expect(cart.ItemNames).ToHaveTextAsync(AllProducts);
    }
}
