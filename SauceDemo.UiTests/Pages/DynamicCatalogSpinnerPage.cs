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

/// <summary>Dynamic Catalog → Spinner: produkty pojawiają się po chwili ładowania.</summary>
public sealed class DynamicCatalogSpinnerPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/dynamic-catalog-spinner.html";

    public ILocator ProductNames => Page.Locator("[data-test^='spinner-item-'][data-test$='-name']");
}
