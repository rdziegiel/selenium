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

    [Test]
    public async Task Inventory_WithoutLogin_RedirectsToLoginPage()
    {
        await Page.GotoAsync("/inventory.html");

        await _loginPage.ExpectLoadedAsync();
        await Expect(_loginPage.ErrorMessage).ToContainTextAsync("when you are logged in");
    }
}
