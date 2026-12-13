using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

using System.Globalization;

namespace SauceDemo.UiTests.Helpers;

public static class StringExtensions
{
    /// <summary>"Sauce Labs Backpack" -> "sauce-labs-backpack" (tak buduje się data-test przycisków).</summary>
    public static string ToSlug(this string value) =>
        value.Trim().ToLowerInvariant().Replace(' ', '-');

    /// <summary>"$29.99" -> 29.99m (niezależnie od kultury systemu).</summary>
    public static decimal ToPrice(this string value) =>
        decimal.Parse(value.Replace("$", "").Trim(), CultureInfo.InvariantCulture);

    /// <summary>29.99m -> "$29.99"</summary>
    public static string ToPriceText(this decimal value) =>
        "$" + value.ToString("0.00", CultureInfo.InvariantCulture);
}
