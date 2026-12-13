using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

using Microsoft.Extensions.Configuration;

namespace SauceDemo.UiTests.Config;

/// <summary>
/// Ustawienia frameworka. Kolejność źródeł (kolejne nadpisują poprzednie):
/// appsettings.json -> appsettings.{TEST_ENV}.json -> zmienne środowiskowe z prefiksem TEST_
/// np. TEST_BaseUrl=https://staging.example.com, TEST_TraceOnFailure=false
/// </summary>
public sealed class TestSettings
{
    public string BaseUrl { get; set; } = "https://www.saucedemo.com";
    public float DefaultTimeoutMs { get; set; } = 10_000;
    public float NavigationTimeoutMs { get; set; } = 30_000;
    public bool TraceOnFailure { get; set; } = true;
    public bool ScreenshotOnFailure { get; set; } = true;
    public string ArtifactsDirectory { get; set; } = "artifacts";
    public PerformanceSettings Performance { get; set; } = new();

    public static TestSettings Current { get; } = Load();

    private static TestSettings Load()
    {
        var environment = Environment.GetEnvironmentVariable("TEST_ENV");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables(prefix: "TEST_")
            .Build();

        return configuration.Get<TestSettings>() ?? new TestSettings();
    }
}
