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

[TestFixture, Category("inventory")]
public class InventoryTests : AuthenticatedTest
{
    [Test, Category("smoke")]
    public async Task Inventory_ShowsAllProducts()
    {
        await Expect(Inventory.Title).ToHaveTextAsync("Products");
        await Expect(Inventory.Items).ToHaveCountAsync(6);
    }

    [TestCase(SortOption.NameAscending)]
    [TestCase(SortOption.NameDescending)]
    public async Task SortByName_OrdersProducts(SortOption option)
    {
        var names = (await Inventory.GetProductsAsync()).Select(p => p.Name);
        var expected = option == SortOption.NameAscending
            ? names.OrderBy(n => n, StringComparer.Ordinal)
            : names.OrderByDescending(n => n, StringComparer.Ordinal);

        await Inventory.SortByAsync(option);

        await Expect(Inventory.ItemNames).ToHaveTextAsync(expected.ToArray());
    }

    [TestCase(SortOption.PriceAscending)]
    [TestCase(SortOption.PriceDescending)]
    public async Task SortByPrice_OrdersProducts(SortOption option)
    {
        var prices = (await Inventory.GetProductsAsync()).Select(p => p.Price);
        var expected = option == SortOption.PriceAscending
            ? prices.Order()
            : prices.OrderDescending();

        await Inventory.SortByAsync(option);

        await Expect(Inventory.ItemPrices)
            .ToHaveTextAsync(expected.Select(p => p.ToPriceText()).ToArray());
    }
}
