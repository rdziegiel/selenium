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

    [Test, Category("smoke")]
    public async Task User_CanCompleteCheckout()
    {
        var information = await GoToCheckoutInformationAsync(ProductNames.Backpack);

        var overview = await information.ContinueAsync(CheckoutInfo.Valid);

        await Expect(overview.ItemNames).ToHaveTextAsync(new[] { ProductNames.Backpack });
        await Expect(overview.Subtotal).ToContainTextAsync("$29.99");
        await Expect(overview.Total).ToContainTextAsync("$32.39");

        var complete = await overview.FinishAsync();

        await Expect(complete.Header).ToHaveTextAsync("Thank you for your order!");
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
}
