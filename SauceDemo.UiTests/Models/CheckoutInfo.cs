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

public sealed record CheckoutInfo(string FirstName, string LastName, string PostalCode)
{
    public static CheckoutInfo Valid => new("Jan", "Kowalski", "30-001");
}
