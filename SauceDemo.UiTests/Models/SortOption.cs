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

public enum SortOption
{
    NameAscending,
    NameDescending,
    PriceAscending,
    PriceDescending
}

public static class SortOptionExtensions
{
    /// <summary>Wartość atrybutu value w kontrolce sortowania.</summary>
    public static string ToValue(this SortOption option) => option switch
    {
        SortOption.NameAscending => "az",
        SortOption.NameDescending => "za",
        SortOption.PriceAscending => "lohi",
        SortOption.PriceDescending => "hilo",
        _ => throw new ArgumentOutOfRangeException(nameof(option), option, null)
    };
}
