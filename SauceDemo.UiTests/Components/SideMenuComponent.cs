using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Components;

/// <summary>
/// Menu boczne (przycisk z trzema kreskami), dostępne na każdej stronie po zalogowaniu.
/// Akcje same otwierają menu, jeśli jest zamknięte.
/// </summary>
public sealed class SideMenuComponent(IPage page)
{
    public ILocator OpenButton => page.Locator("#react-burger-menu-btn");
    public ILocator CloseButton => page.Locator("#react-burger-cross-btn");

    public ILocator AllItemsLink => DataTest("inventory-sidebar-link");
    public ILocator DynamicCatalogLink => DataTest("dynamic-catalog-sidebar-link");
    public ILocator DynamicCatalogSubmenu => DataTest("dynamic-catalog-submenu");
    public ILocator LazyLoadLink => DataTest("dynamic-catalog-lazy-load-link");
    public ILocator SpinnerLink => DataTest("dynamic-catalog-spinner-link");
    public ILocator SliderLink => DataTest("dynamic-catalog-slider-link");
    public ILocator AboutLink => DataTest("about-sidebar-link");
    public ILocator LogoutLink => DataTest("logout-sidebar-link");
    public ILocator ResetAppStateLink => DataTest("reset-sidebar-link");

    /// <summary>
    /// Panel menu (react-burger-menu). Stan otwarcia mówi atrybut aria-hidden panelu.
    /// Zamknięte menu najpierw jest tylko wysunięte poza ekran (Playwright uznaje jego linki za widoczne),
    /// a atrybut hidden (display: none) dostaje dopiero ok. 0,5 s później, po zakończeniu animacji.
    /// </summary>
    public ILocator Panel => page.Locator(".bm-menu-wrap");

    public async Task<bool> IsOpenAsync() => await Panel.GetAttributeAsync("aria-hidden") == "false";

    /// <summary>
    /// Otwiera menu. Najpierw czeka, aż zamknięte menu się ustabilizuje (atrybut hidden): kliknięcie
    /// w ciągu ok. 0,5 s od wyrenderowania strony albo od zamknięcia menu otwiera je tylko pozornie —
    /// spóźnione hidden="true" ukrywa panel mimo aria-hidden="false" i linki pozostają niewidoczne
    /// (błąd komponentu menu w aplikacji, widoczny na wolniejszych maszynach CI).
    /// </summary>
    public async Task OpenAsync()
    {
        await Assertions.Expect(Panel).ToBeHiddenAsync();
        await OpenButton.ClickAsync();
        await Assertions.Expect(Panel).ToHaveAttributeAsync("aria-hidden", "false");
        await Assertions.Expect(Panel).ToBeVisibleAsync();
    }

    /// <summary>Zamyka menu przyciskiem X i czeka do końca animacji (panel ukryty).</summary>
    public async Task CloseAsync()
    {
        await CloseButton.ClickAsync();
        await Assertions.Expect(Panel).ToHaveAttributeAsync("aria-hidden", "true");
        await Assertions.Expect(Panel).ToBeHiddenAsync();
    }

    public async Task<InventoryPage> GoToAllItemsAsync()
    {
        await ClickInMenuAsync(AllItemsLink);
        var inventory = new InventoryPage(page);
        await inventory.ExpectLoadedAsync();
        return inventory;
    }

    /// <summary>Rozwija lub zwija podmenu Dynamic Catalog.</summary>
    public Task ToggleDynamicCatalogAsync() => ClickInMenuAsync(DynamicCatalogLink);

    public Task<DynamicCatalogLazyLoadPage> OpenLazyLoadCatalogAsync() =>
        OpenDynamicCatalogAsync(LazyLoadLink, new DynamicCatalogLazyLoadPage(page));

    public Task<DynamicCatalogSpinnerPage> OpenSpinnerCatalogAsync() =>
        OpenDynamicCatalogAsync(SpinnerLink, new DynamicCatalogSpinnerPage(page));

    public Task<DynamicCatalogSliderPage> OpenSliderCatalogAsync() =>
        OpenDynamicCatalogAsync(SliderLink, new DynamicCatalogSliderPage(page));

    /// <summary>Klika "About" (zewnętrzna strona saucelabs.com, w tej samej karcie).</summary>
    public Task ClickAboutAsync() => ClickInMenuAsync(AboutLink);

    public async Task<LoginPage> LogoutAsync()
    {
        await ClickInMenuAsync(LogoutLink);
        var login = new LoginPage(page);
        await login.ExpectLoadedAsync();
        return login;
    }

    public Task ResetAppStateAsync() => ClickInMenuAsync(ResetAppStateLink);

    private async Task<T> OpenDynamicCatalogAsync<T>(ILocator link, T target) where T : BasePage
    {
        if (!await IsOpenAsync() || await DynamicCatalogLink.GetAttributeAsync("aria-expanded") != "true")
        {
            await ToggleDynamicCatalogAsync();
            await Assertions.Expect(DynamicCatalogLink).ToHaveAttributeAsync("aria-expanded", "true");
        }

        await link.ClickAsync();
        await target.ExpectLoadedAsync();
        return target;
    }

    private async Task ClickInMenuAsync(ILocator link)
    {
        if (!await IsOpenAsync())
        {
            await OpenAsync();
        }

        await link.ClickAsync();
    }

    private ILocator DataTest(string value) => page.Locator($"[data-test='{value}']");
}
