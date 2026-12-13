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

public sealed class CheckoutInformationPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/checkout-step-one.html";

    public ILocator ErrorMessage => DataTest("error");

    public async Task FillAsync(CheckoutInfo info)
    {
        await DataTest("firstName").FillAsync(info.FirstName);
        await DataTest("lastName").FillAsync(info.LastName);
        await DataTest("postalCode").FillAsync(info.PostalCode);
    }

    /// <summary>Klika "Continue" bez oczekiwania na przejście (np. gdy testujemy walidację).</summary>
    public Task SubmitAsync() => DataTest("continue").ClickAsync();

    public async Task<CheckoutOverviewPage> ContinueAsync(CheckoutInfo info)
    {
        await FillAsync(info);
        await SubmitAsync();
        var overview = new CheckoutOverviewPage(Page);
        await overview.ExpectLoadedAsync();
        return overview;
    }
}
