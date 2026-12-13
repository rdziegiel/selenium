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

public sealed record Product(string Name, decimal Price);

public static class ProductNames
{
    public const string Backpack = "Sauce Labs Backpack";
    public const string BikeLight = "Sauce Labs Bike Light";
    public const string BoltTShirt = "Sauce Labs Bolt T-Shirt";
}
