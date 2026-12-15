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
    public async Task CartBadgeAndButtons_SurvivePageReload()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync("1");

        await Page.ReloadAsync();

        await Expect(Inventory.Header.CartBadge).ToHaveTextAsync("1");
        await Expect(Inventory.RemoveButton(ProductNames.Backpack)).ToBeVisibleAsync();
    }

    [Test]
    public async Task CartContents_SurvivePageReload()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        await Inventory.AddToCartAsync(ProductNames.BikeLight);
        var cart = await Inventory.Header.OpenCartAsync();

        await Page.ReloadAsync();

        await Expect(cart.ItemNames).ToHaveTextAsync(new[] { ProductNames.Backpack, ProductNames.BikeLight });
    }

    [Test]
    public async Task CartContents_SurviveLoggingOutAndBackIn()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        var login = await Inventory.Header.LogoutAsync();

        var inventory = await login.LoginAsAsync(Users.Standard);

        await Expect(inventory.Header.CartBadge).ToHaveTextAsync("1");
        var cart = await inventory.Header.OpenCartAsync();
        await Expect(cart.ItemNames).ToHaveTextAsync(new[] { ProductNames.Backpack });
    }

    [Test]
    public async Task ProductAddedInInventory_CanBeRemovedInDetails()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);

        var details = await Inventory.OpenProductAsync(ProductNames.Backpack);

        await Expect(details.RemoveButton).ToBeVisibleAsync();
        await Expect(details.AddToCartButton).ToBeHiddenAsync();
    }

    [Test]
    public async Task ProductRemovedInDetails_CanBeAddedAgainInInventory()
    {
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        var details = await Inventory.OpenProductAsync(ProductNames.Backpack);
        await details.RemoveFromCartAsync();

        var inventory = await details.BackToProductsAsync();

        await Expect(inventory.AddToCartButton(ProductNames.Backpack)).ToBeVisibleAsync();
        await Expect(inventory.RemoveButton(ProductNames.Backpack)).ToBeHiddenAsync();
        await Expect(inventory.Header.CartBadge).ToBeHiddenAsync();
    }

    [Test]
    public async Task ContinueShopping_ReturnsToInventory()
    {
        var cart = await Inventory.Header.OpenCartAsync();

        var inventory = await cart.ContinueShoppingAsync();

        await Expect(inventory.Title).ToHaveTextAsync("Products");
    }
}
