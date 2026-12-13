using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests;

/// <summary>
/// Uruchamia się raz przed wszystkimi testami w przestrzeni nazw SauceDemo.UiTests i podrzednych (Tests, Base, ...). Klasa MUSI lezec w korzeniu tej przestrzeni.
/// Loguje się jednorazowo i zapisuje sesję do pliku, dzięki czemu testy
/// "po zalogowaniu" nie powtarzają ekranu logowania (szybciej i stabilniej).
/// </summary>
[SetUpFixture]
public sealed class GlobalSetup
{
    [OneTimeSetUp]
    public async Task CreateAuthenticatedState()
    {
        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        var context = await browser.NewContextAsync(new() { BaseURL = TestSettings.Current.BaseUrl });
        var page = await context.NewPageAsync();

        var loginPage = new LoginPage(page);
        await loginPage.OpenAsync();
        var inventory = await loginPage.LoginAsAsync(Users.Standard);
        await Assertions.Expect(inventory.Title).ToHaveTextAsync("Products");

        Directory.CreateDirectory(Path.GetDirectoryName(AuthState.StandardUser)!);
        await context.StorageStateAsync(new() { Path = AuthState.StandardUser });
    }
}
