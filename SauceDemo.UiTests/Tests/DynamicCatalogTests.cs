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

/// <summary>Menu → Dynamic Catalog: trzy warianty katalogu (Lazy Load, Spinner, Slider).</summary>
[TestFixture, Category("dynamic-catalog"), Category("buttons")]
public class DynamicCatalogTests : AuthenticatedTest
{
    private SideMenuComponent Menu => Inventory.Header.Menu;

    [Test]
    public async Task LazyLoad_LoadsMoreProducts_OnScroll()
    {
        var catalog = await Menu.OpenLazyLoadCatalogAsync();
        await Expect(catalog.ProductName(0)).ToBeVisibleAsync();
        var initiallyLoaded = await catalog.LoadedProductNames.CountAsync();

        await catalog.ScrollToPlaceholdersAsync();

        // Indeksy są kolejne, więc pojawienie się nazwy o kolejnym indeksie = doładowanie.
        // Aplikacja celowo opóźnia doładowanie (ok. 1-2 s), stąd dłuższy timeout.
        await Expect(catalog.ProductName(initiallyLoaded)).ToBeVisibleAsync(new() { Timeout = 10_000 });
    }

    [Test]
    public async Task Spinner_ShowsAllProducts_AfterLoading()
    {
        var catalog = await Menu.OpenSpinnerCatalogAsync();

        await Expect(catalog.ProductNames).ToHaveCountAsync(ProductNames.All.Length);
    }

    [Test]
    public async Task Slider_HasDotForEveryProduct()
    {
        var slider = await Menu.OpenSliderCatalogAsync();

        await Expect(slider.Dots).ToHaveCountAsync(ProductNames.All.Length);
        await Expect(slider.CurrentProductName).Not.ToBeEmptyAsync();
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public async Task SliderDot_ShowsSelectedProduct(int index)
    {
        await Page.Clock.InstallAsync();
        var slider = await Menu.OpenSliderCatalogAsync();
        await Expect(slider.ActiveDot).ToHaveCountAsync(1);
        await slider.PauseAutoplayAsync();

        // Jeśli wybrany slajd już jest aktywny, najpierw przechodzimy na odległy,
        // żeby kliknięcie naprawdę coś zmieniało.
        if (await slider.GetActiveIndexAsync() == index)
        {
            var other = (index + 3) % ProductNames.All.Length;
            await slider.ShowProductAsync(other);
            await Expect(slider.Dot(other)).ToHaveAttributeAsync("aria-current", "true");
        }
        var expectedName = await slider.GetDotProductNameAsync(index);

        await slider.ShowProductAsync(index);

        await Expect(slider.CurrentProductName).ToHaveTextAsync(expectedName);
        await Expect(slider.Dot(index)).ToHaveAttributeAsync("aria-current", "true");
    }
}
