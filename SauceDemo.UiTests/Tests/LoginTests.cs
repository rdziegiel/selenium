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

[TestFixture, Category("login")]
public class LoginTests : BaseTest
{
    private LoginPage _loginPage = null!;

    [SetUp]
    public async Task OpenLoginPage()
    {
        _loginPage = new LoginPage(Page);
        await _loginPage.OpenAsync();
    }

    [Test, Category("smoke")]
    public async Task ValidUser_CanLogIn()
    {
        var inventory = await _loginPage.LoginAsAsync(Users.Standard);

        await Expect(inventory.Title).ToHaveTextAsync("Products");
    }

    [TestCase("locked_out_user", "secret_sauce", "this user has been locked out")]
    [TestCase("standard_user", "wrong_password", "do not match any user")]
    [TestCase(" standard_user ", "secret_sauce", "do not match any user")]
    [TestCase("STANDARD_USER", "secret_sauce", "do not match any user")]
    [TestCase("standard_user", "SECRET_SAUCE", "do not match any user")]
    [TestCase("", "secret_sauce", "Username is required")]
    [TestCase("standard_user", "", "Password is required")]
    public async Task InvalidLogin_ShowsError(string username, string password, string expectedError)
    {
        await _loginPage.LoginAsync(username, password);

        await Expect(_loginPage.ErrorMessage).ToContainTextAsync(expectedError);
    }

    [Test, Category("buttons")]
    public async Task ErrorCloseButton_HidesError()
    {
        await _loginPage.LoginAsync("", "");
        await Expect(_loginPage.ErrorMessage).ToBeVisibleAsync();

        await _loginPage.CloseErrorAsync();

        await Expect(_loginPage.ErrorMessage).ToBeHiddenAsync();
    }

    [Test]
    public async Task Logout_ReturnsToLoginPage()
    {
        var inventory = await _loginPage.LoginAsAsync(Users.Standard);

        var loginPage = await inventory.Header.LogoutAsync();

        await Expect(loginPage.LoginButton).ToBeVisibleAsync();
    }

    [TestCase("/inventory.html")]
    [TestCase("/inventory-item.html")]
    [TestCase("/cart.html")]
    [TestCase("/checkout-step-one.html")]
    [TestCase("/checkout-step-two.html")]
    [TestCase("/checkout-complete.html")]
    [TestCase("/dynamic-catalog-lazy-load.html")]
    [TestCase("/dynamic-catalog-spinner.html")]
    [TestCase("/dynamic-catalog-slider.html")]
    public async Task Page_WithoutLogin_RedirectsToLoginPage(string path)
    {
        await Page.GotoAsync(path);

        await _loginPage.ExpectLoadedAsync();
        await Expect(_loginPage.ErrorMessage)
            .ToContainTextAsync($"You can only access '{path}' when you are logged in");
    }

    [Test]
    public async Task GoingBack_AfterLogout_DoesNotRestoreAccess()
    {
        var inventory = await _loginPage.LoginAsAsync(Users.Standard);
        var loginPage = await inventory.Header.LogoutAsync();

        await Page.GoBackAsync();

        await Expect(loginPage.ErrorMessage)
            .ToContainTextAsync("You can only access '/inventory.html' when you are logged in");
        await loginPage.ExpectLoadedAsync();
        await Expect(inventory.Items).ToHaveCountAsync(0);
    }
}
