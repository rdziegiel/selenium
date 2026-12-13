using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Models;

public sealed record User(string Username, string Password);

/// <summary>Publiczne dane demo. Dla prawdziwej aplikacji trzymaj sekrety w zmiennych środowiskowych.</summary>
public static class Users
{
    private const string DemoPassword = "secret_sauce";

    public static readonly User Standard = new("standard_user", DemoPassword);
    public static readonly User LockedOut = new("locked_out_user", DemoPassword);
    public static readonly User Problem = new("problem_user", DemoPassword);
}
