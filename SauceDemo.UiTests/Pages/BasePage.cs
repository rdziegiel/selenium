using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

using System.Text.RegularExpressions;

namespace SauceDemo.UiTests.Pages;

/// <summary>
/// Bazowa klasa Page Object. Strony wystawiają lokatory i akcje,
/// a asercje biznesowe zostają w testach.
/// </summary>
public abstract class BasePage(IPage page)
{
    protected IPage Page { get; } = page;

    /// <summary>Adres względny względem BaseUrl.</summary>
    public abstract string RelativeUrl { get; }

    public async Task OpenAsync()
    {
        await Page.GotoAsync(RelativeUrl);
        await ExpectLoadedAsync();
    }

    /// <summary>
    /// Synchronizacja: czeka (z retry), aż przeglądarka znajdzie się pod adresem tej strony.
    /// Dopuszcza parametry zapytania (np. /inventory-item.html?id=4).
    /// </summary>
    public async Task ExpectLoadedAsync() =>
        await Assertions.Expect(Page).ToHaveURLAsync(new Regex($"{Regex.Escape(RelativeUrl)}(\\?.*)?$"));

    /// <summary>Aplikacja oznacza elementy atrybutem data-test - najstabilniejszy lokator.</summary>
    protected ILocator DataTest(string value) => Page.Locator($"[data-test='{value}']");
}
