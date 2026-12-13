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

/// <summary>
/// Dynamic Catalog → Slider: karuzela z jednym produktem naraz. Przewija się sama (co ok. 2 s),
/// a kropki pod spodem pozwalają wybrać produkt.
/// </summary>
public sealed class DynamicCatalogSliderPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/dynamic-catalog-slider.html";

    public ILocator CurrentProductName => DataTest("dynamic-catalog-slider-item-name");
    public ILocator Dots => Page.Locator("[data-test^='dynamic-catalog-slider-dot-']");
    public ILocator ActiveDot => Page.Locator("[data-test^='dynamic-catalog-slider-dot-'][aria-current='true']");

    public ILocator Dot(int index) => DataTest($"dynamic-catalog-slider-dot-{index}");

    /// <summary>Indeks aktualnie wyświetlanego produktu (z atrybutu data-test aktywnej kropki).</summary>
    public async Task<int> GetActiveIndexAsync()
    {
        var dataTest = await ActiveDot.GetAttributeAsync("data-test");
        return int.Parse(dataTest!.Split('-')[^1]);
    }

    /// <summary>Nazwa produktu, którą pokazuje kropka (aria-label: "Show &lt;nazwa&gt;").</summary>
    public async Task<string> GetDotProductNameAsync(int index) =>
        (await Dot(index).GetAttributeAsync("aria-label"))!.Replace("Show ", "");

    public Task ShowProductAsync(int index) => Dot(index).ClickAsync();
}
