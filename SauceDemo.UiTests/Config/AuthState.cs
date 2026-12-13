using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Config;

/// <summary>Ścieżki do zapisanych stanów sesji (Playwright storageState).</summary>
public static class AuthState
{
    public static string StandardUser =>
        Path.Combine(AppContext.BaseDirectory, ".auth", "standard_user.json");
}
