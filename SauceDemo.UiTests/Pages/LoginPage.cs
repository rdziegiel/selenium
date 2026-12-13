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

public sealed class LoginPage(IPage page) : BasePage(page)
{
    public override string RelativeUrl => "/";

    private ILocator UsernameInput => DataTest("username");
    private ILocator PasswordInput => DataTest("password");
    public ILocator LoginButton => DataTest("login-button");
    public ILocator ErrorMessage => DataTest("error");
    public ILocator ErrorCloseButton => DataTest("error-button");

    /// <summary>Zamyka komunikat błędu przyciskiem X.</summary>
    public Task CloseErrorAsync() => ErrorCloseButton.ClickAsync();

    public async Task LoginAsync(string username, string password)
    {
        await UsernameInput.FillAsync(username);
        await PasswordInput.FillAsync(password);
        await LoginButton.ClickAsync();
    }

    /// <summary>Loguje i zwraca stronę produktów (zakłada udane logowanie).</summary>
    public async Task<InventoryPage> LoginAsAsync(User user)
    {
        await LoginAsync(user.Username, user.Password);
        var inventory = new InventoryPage(Page);
        await inventory.ExpectLoadedAsync();
        return inventory;
    }
}
