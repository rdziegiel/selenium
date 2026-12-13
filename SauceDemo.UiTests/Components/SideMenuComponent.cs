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
    /// Panel menu. Zamknięte menu jest tylko wysunięte poza ekran (Playwright uznaje jego linki za widoczne),
    /// dlatego o stanie menu mówi atrybut aria-hidden panelu, a nie widoczność linków.
    /// </summary>
    public ILocator Panel => page.Locator(".bm-menu-wrap");

    public async Task<bool> IsOpenAsync() => await Panel.GetAttributeAsync("aria-hidden") == "false";

    public async Task OpenAsync()
    {
        await OpenButton.ClickAsync();
        await Assertions.Expect(Panel).ToHaveAttributeAsync("aria-hidden", "false");
    }

    /// <summary>Zamyka menu przyciskiem X.</summary>
    public async Task CloseAsync()
    {
        await CloseButton.ClickAsync();
        await Assertions.Expect(Panel).ToHaveAttributeAsync("aria-hidden", "true");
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

    // Tuż po wejściu na stronę aplikacja potrafi się jeszcze raz przerysować i zamknąć świeżo otwarte menu
    // (trace: aria-hidden="false" potwierdzone, chwilę później link "not visible" aż do timeoutu).
    // Jeśli kliknięcie się nie uda, a menu jest zamknięte, otwieramy je ponownie i próbujemy jeszcze raz.
    private const int MenuClickAttempts = 3;
    private const float MenuClickRetryTimeoutMs = 3000;

    private async Task ClickInMenuAsync(ILocator link)
    {
        for (var attempt = 1; ; attempt++)
        {
            if (!await IsOpenAsync())
            {
                await OpenAsync();
            }

            var isLastAttempt = attempt == MenuClickAttempts;
            try
            {
                await link.ClickAsync(new() { Timeout = isLastAttempt ? null : MenuClickRetryTimeoutMs });
                return;
            }
            catch (TimeoutException) when (!isLastAttempt)
            {
                if (await IsOpenAsync())
                {
                    throw; // menu otwarte, a link nie działa: to prawdziwy błąd, nie ponawiamy
                }
                // Menu zamknęło się samo: kolejna próba.
            }
        }
    }

    private ILocator DataTest(string value) => page.Locator($"[data-test='{value}']");
}
