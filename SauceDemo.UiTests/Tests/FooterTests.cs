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

namespace SauceDemo.UiTests.Tests;

/// <summary>Linki w stopce. Zewnętrzne serwisy są podmienione atrapą (StubExternalSiteAsync).</summary>
[TestFixture, Category("footer"), Category("buttons")]
public class FooterTests : AuthenticatedTest
{
    [TestCase("social-x", "https://x.com/saucelabs")]
    [TestCase("social-facebook", "https://www.facebook.com/saucelabs")]
    [TestCase("social-linkedin", "https://www.linkedin.com/company/sauce-labs/")]
    public async Task SocialLink_OpensProfileInNewTab(string dataTest, string expectedUrl)
    {
        await StubExternalSiteAsync(new Regex(@"^https://(x\.com|www\.facebook\.com|www\.linkedin\.com)/"));
        var link = Inventory.Footer.SocialLink(dataTest);

        var newTab = await Context.RunAndWaitForPageAsync(() => link.ClickAsync());

        await Expect(newTab).ToHaveURLAsync(expectedUrl);
        await Expect(Page).ToHaveURLAsync(new Regex(@"/inventory\.html$")); // aplikacja zostaje w pierwszej karcie
        await Expect(link).ToHaveAttributeAsync("rel", new Regex("noreferrer"));
    }
}
