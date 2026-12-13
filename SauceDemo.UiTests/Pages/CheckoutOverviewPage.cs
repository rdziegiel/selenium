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

public sealed class CheckoutOverviewPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/checkout-step-two.html";

    public ILocator ItemNames => DataTest("inventory-item-name");
    public ILocator Subtotal => DataTest("subtotal-label");
    public ILocator Tax => DataTest("tax-label");
    public ILocator Total => DataTest("total-label");

    /// <summary>"Cancel" na podsumowaniu wraca do listy produktów (koszyk zostaje).</summary>
    public async Task<InventoryPage> CancelAsync()
    {
        await DataTest("cancel").ClickAsync();
        var inventory = new InventoryPage(Page);
        await inventory.ExpectLoadedAsync();
        return inventory;
    }

    public async Task<CheckoutCompletePage> FinishAsync()
    {
        await DataTest("finish").ClickAsync();
        var complete = new CheckoutCompletePage(Page);
        await complete.ExpectLoadedAsync();
        return complete;
    }
}
