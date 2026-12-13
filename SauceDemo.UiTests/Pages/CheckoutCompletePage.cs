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

public sealed class CheckoutCompletePage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/checkout-complete.html";

    public ILocator Header => DataTest("complete-header");
    public ILocator GeneratePdfOrderButton => DataTest("generate-pdf-order");

    /// <summary>Klika "Generate PDF order" i zwraca pobrany plik.</summary>
    public Task<IDownload> GeneratePdfOrderAsync() =>
        Page.RunAndWaitForDownloadAsync(() => GeneratePdfOrderButton.ClickAsync());

    public async Task<InventoryPage> BackToProductsAsync()
    {
        await DataTest("back-to-products").ClickAsync();
        var inventory = new InventoryPage(Page);
        await inventory.ExpectLoadedAsync();
        return inventory;
    }
}
