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

[TestFixture, Category("checkout")]
public class CheckoutTests : AuthenticatedTest
{
    private async Task<CheckoutInformationPage> GoToCheckoutInformationAsync(string productName)
    {
        await Inventory.AddToCartAsync(productName);
        var cart = await Inventory.Header.OpenCartAsync();
        return await cart.CheckoutAsync();
    }

    /// <summary>Suma cen produktów odczytanych z listy produktów.</summary>
    private async Task<decimal> GetSubtotalAsync(params string[] productNames)
    {
        var selected = (await Inventory.GetProductsAsync()).Where(p => productNames.Contains(p.Name)).ToList();
        Assert.That(selected, Has.Count.EqualTo(productNames.Length));
        return selected.Sum(p => p.Price);
    }

    /// <summary>Podatek wynosi 8% sumy, zaokrąglony do centa.</summary>
    private async Task ExpectTotalsAsync(CheckoutOverviewPage overview, decimal subtotal)
    {
        var tax = Math.Round(subtotal * 0.08m, 2, MidpointRounding.AwayFromZero);
        await Expect(overview.Subtotal).ToHaveTextAsync($"Item total: {subtotal.ToPriceText()}");
        await Expect(overview.Tax).ToHaveTextAsync($"Tax: {tax.ToPriceText()}");
        await Expect(overview.Total).ToHaveTextAsync($"Total: {(subtotal + tax).ToPriceText()}");
    }

    [Test, Category("smoke")]
    public async Task User_CanCompleteCheckout()
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);

        var overview = await information.ContinueAsync(CheckoutInfo.Valid);

        await Expect(overview.ItemNames).ToHaveTextAsync(new[] { ProductNames.Backpack });
        await Expect(overview.Subtotal).ToContainTextAsync("$29.99");
        await Expect(overview.Tax).ToContainTextAsync("$2.40");
        await Expect(overview.Total).ToContainTextAsync("$32.39");

        var complete = await overview.FinishAsync();

        await Expect(complete.Header).ToHaveTextAsync("Thank you for your order!");
    }

    private static IEnumerable<TestCaseData> Carts()
    {
        yield return new TestCaseData(arg: new[] { ProductNames.BikeLight })
            .SetArgDisplayNames("one product");
        yield return new TestCaseData(arg: new[] { ProductNames.BikeLight, ProductNames.BoltTShirt, ProductNames.Onesie })
            .SetArgDisplayNames("three products");
        yield return new TestCaseData(arg: ProductNames.All)
            .SetArgDisplayNames("all products");
    }

    [TestCaseSource(nameof(Carts))]
    public async Task Totals_MatchProductsInCart(string[] productNames)
    {
        var subtotal = await GetSubtotalAsync(productNames);
        foreach (var productName in productNames)
        {
            await Inventory.AddToCartAsync(productName);
        }
        var cart = await Inventory.Header.OpenCartAsync();
        var information = await cart.CheckoutAsync();

        var overview = await information.ContinueAsync(CheckoutInfo.Valid);

        await Expect(overview.ItemNames).ToHaveTextAsync(productNames);
        await ExpectTotalsAsync(overview, subtotal);
    }

    [Test]
    public async Task Totals_ExcludeProductRemovedFromCart()
    {
        var subtotal = await GetSubtotalAsync(ProductNames.BikeLight);
        await Inventory.AddToCartAsync(ProductNames.Backpack);
        await Inventory.AddToCartAsync(ProductNames.BikeLight);
        var cart = await Inventory.Header.OpenCartAsync();
        await cart.RemoveAsync(ProductNames.Backpack);
        var information = await cart.CheckoutAsync();

        var overview = await information.ContinueAsync(CheckoutInfo.Valid);

        await Expect(overview.ItemNames).ToHaveTextAsync(new[] { ProductNames.BikeLight });
        await ExpectTotalsAsync(overview, subtotal);
    }

    [TestCase("", "Kowalski", "30-001", "First Name is required")]
    [TestCase("Jan", "", "30-001", "Last Name is required")]
    [TestCase("Jan", "Kowalski", "", "Postal Code is required")]
    public async Task IncompleteForm_ShowsValidationError(
        string firstName, string lastName, string postalCode, string expectedError)
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);

        await information.FillAsync(new CheckoutInfo(firstName, lastName, postalCode));
        await information.SubmitAsync();

        await Expect(information.ErrorMessage).ToContainTextAsync(expectedError);
    }

    [Test, Category("buttons")]
    public async Task ErrorCloseButton_HidesValidationError()
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);
        await information.SubmitAsync();
        await Expect(information.ErrorMessage).ToBeVisibleAsync();

        await information.CloseErrorAsync();

        await Expect(information.ErrorMessage).ToBeHiddenAsync();
    }

    [Test, Category("buttons")]
    public async Task CancelOnInformation_ReturnsToCart()
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);

        var cart = await information.CancelAsync();

        await Expect(cart.ItemNames).ToHaveTextAsync(new[] { ProductNames.Backpack });
    }

    [Test, Category("buttons")]
    public async Task CancelOnOverview_ReturnsToInventory_AndKeepsCart()
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);
        var overview = await information.ContinueAsync(CheckoutInfo.Valid);

        var inventory = await overview.CancelAsync();

        await Expect(inventory.Title).ToHaveTextAsync("Products");
        await Expect(inventory.Header.CartBadge).ToHaveTextAsync("1");
    }

    [Test, Category("buttons")]
    public async Task GeneratePdfOrder_DownloadsPdfReceipt()
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);
        var overview = await information.ContinueAsync(CheckoutInfo.Valid);
        var complete = await overview.FinishAsync();

        var download = await complete.GeneratePdfOrderAsync();

        Assert.That(download.SuggestedFilename, Does.Match(@"^swag-labs-order-.+\.pdf$"));
        var content = await File.ReadAllBytesAsync((await download.PathAsync())!);
        Assert.Multiple(() =>
        {
            Assert.That(content, Has.Length.GreaterThan(1000), "PDF jest podejrzanie mały");
            Assert.That(System.Text.Encoding.ASCII.GetString(content, 0, 5), Is.EqualTo("%PDF-"), "To nie jest plik PDF");
        });
    }

    [Test, Category("buttons")]
    public async Task BackHome_AfterOrder_ReturnsToInventoryWithEmptyCart()
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);
        var overview = await information.ContinueAsync(CheckoutInfo.Valid);
        var complete = await overview.FinishAsync();

        var inventory = await complete.BackToProductsAsync();

        await Expect(inventory.Title).ToHaveTextAsync("Products");
        await Expect(inventory.Header.CartBadge).ToBeHiddenAsync();
    }
}
