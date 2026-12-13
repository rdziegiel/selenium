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

/// <summary>Stopka z linkami do serwisów społecznościowych (otwierają się w nowej karcie).</summary>
public sealed class FooterComponent(IPage page)
{
    public ILocator XLink => page.Locator("[data-test='social-x']");
    public ILocator FacebookLink => page.Locator("[data-test='social-facebook']");
    public ILocator LinkedInLink => page.Locator("[data-test='social-linkedin']");

    public ILocator SocialLink(string dataTest) => page.Locator($"[data-test='{dataTest}']");
}
