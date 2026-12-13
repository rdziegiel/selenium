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

/// <summary>Dynamic Catalog → Lazy Load: produkty doładowują się przy przewijaniu.</summary>
public sealed class DynamicCatalogLazyLoadPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/dynamic-catalog-lazy-load.html";

    /// <summary>Nazwy już załadowanych produktów (niezaładowane mają tylko placeholder).</summary>
    public ILocator LoadedProductNames => Page.Locator("[data-test^='lazy-load-item-'][data-test$='-name']");

    public ILocator ProductName(int index) => DataTest($"lazy-load-item-{index}-name");

    /// <summary>Pozycje jeszcze niezaładowane (szare placeholdery na końcu listy).</summary>
    public ILocator Placeholders => Page.Locator("[data-test^='lazy-load-item-'][data-test$='-placeholder']");

    /// <summary>Przewija do pierwszego placeholdera; jego pojawienie się na ekranie wyzwala doładowanie.</summary>
    public Task ScrollToPlaceholdersAsync() => Placeholders.First.ScrollIntoViewIfNeededAsync();
}
