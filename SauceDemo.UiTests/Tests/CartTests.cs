using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;

namespace SauceDemo.UiTests.Tests;

[TestFixture, Category("cart")]
public class CartTests : AuthenticatedTest
{
    [Test, Category("smoke")]
    public async Task AddedProducts_AreVisibleInCart()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        await Inventory.AddToCartAsync(ProductNames.BikeLight);

        var cart = await Inventory.Header.OpenCartAsync();

        await Expect(cart.Items).ToHaveCountAsync(2);
        await Expect(cart.Item(ProductNames.Backpack)).ToBeVisibleAsync();
        await Expect(cart.Item(ProductNames.BikeLight)).ToBeVisibleAsync();
    }

    [Test]
    public async Task CartBadge_ReflectsAddingAndRemovingProducts()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync("1");

        await Inventory.AddToCartAsync(ProductNames.BoltTShirt);
        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync("2");

        await Inventory.RemoveFromCartAsync(ProductNames.Backpack);
        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync("1");

        await Inventory.RemoveFromCartAsync(ProductNames.BoltTShirt);
        await Expect(Inventory.Header.CartBadge).ToBeHiddenAsync();
    }

    [Test]
    public async Task RemovingProductInCart_UpdatesList()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        await Inventory.AddToCartAsync(ProductNames.BikeLight);
        var cart = await Inventory.Header.OpenCartAsync();

        await cart.RemoveAsync(ProductNames.Backpack);

        await Expect(cart.Items).ToHaveCountAsync(1);
        await Expect(cart.Item(ProductNames.Backpack)).ToHaveCountAsync(0);
    }

    [Test, Category("buttons")]
    public async Task ProductName_InCart_OpensProductDetails()
    {
        await Inventory.AddToCartAsync(ProductNames.BikeLight);
        var cart = await Inventory.Header.OpenCartAsync();

        var details = await cart.OpenProductAsync(ProductNames.BikeLight);

        await Expect(details.Name).ToHaveTextAsync(ProductNames.BikeLight);
        await Expect(details.RemoveButton).ToBeVisibleAsync();
    }

    [Test]
    public async Task ContinueShopping_ReturnsToInventory()
    {
        var cart = await Inventory.Header.OpenCartAsync();

        var inventory = await cart.ContinueShoppingAsync();

        await Expect(inventory.Title).ToHaveTextAsync("Products");
    }
}
