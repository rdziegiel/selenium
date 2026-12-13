using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

using System.Text.RegularExpressions;

namespace SauceDemo.UiTests.Base;

/// <summary>
/// Bazowa klasa testów. Dziedziczy po PageTest (Playwright.NUnit), który zapewnia
/// Playwright, Browser, Context i Page - osobne dla każdego testu.
/// Dodaje: konfigurację, timeouty oraz zbieranie artefaktów (trace, screenshot) przy porażce.
/// </summary>
public abstract class BaseTest : PageTest
{
    protected static TestSettings Settings => TestSettings.Current;

    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = Settings.BaseUrl,
        ViewportSize = new ViewportSize { Width = 1366, Height = 768 },
        Locale = "en-US",
        IgnoreHTTPSErrors = true
    };

    [SetUp]
    public async Task ConfigureContext()
    {
        Context.SetDefaultTimeout(Settings.DefaultTimeoutMs);
        Context.SetDefaultNavigationTimeout(Settings.NavigationTimeoutMs);

        if (Settings.TraceOnFailure)
        {
            await Context.Tracing.StartAsync(new()
            {
                Screenshots = true,
                Snapshots = true,
                Sources = true
            });
        }
    }

    // NUnit wykonuje TearDown od klasy najbardziej pochodnej, więc ta metoda
    // działa PRZED zamknięciem kontekstu przez PageTest - strona jest jeszcze dostępna.
    [TearDown]
    public async Task CollectArtifactsOnFailure()
    {
        var failed = TestContext.CurrentContext.Result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed;
        var directory = GetArtifactsDirectory();

        if (failed && Settings.ScreenshotOnFailure)
        {
            try
            {
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, "screenshot.png");
                await Page.ScreenshotAsync(new() { Path = path, FullPage = true });
                TestContext.AddTestAttachment(path, "Screenshot on failure");
            }
            catch (Exception ex)
            {
                TestContext.Out.WriteLine($"Could not capture screenshot: {ex.Message}");
            }
        }

        if (Settings.TraceOnFailure)
        {
            if (failed)
            {
                Directory.CreateDirectory(directory);
                var tracePath = Path.Combine(directory, "trace.zip");
                await Context.Tracing.StopAsync(new() { Path = tracePath });
                TestContext.AddTestAttachment(tracePath, "Playwright trace");
            }
            else
            {
                await Context.Tracing.StopAsync(); // odrzucamy trace dla testów zielonych
            }
        }
    }

    /// <summary>
    /// Podstawia atrapę strony pod zewnętrzne adresy (np. saucelabs.com, x.com), żeby testy linków
    /// sprawdzały działanie przycisku, a nie dostępność cudzego serwisu.
    /// </summary>
    protected Task StubExternalSiteAsync(Regex url) =>
        Context.RouteAsync(url, route => route.FulfillAsync(new()
        {
            Status = 200,
            ContentType = "text/html",
            Body = "<html><body>external site stub</body></html>"
        }));

    private static string GetArtifactsDirectory()
    {
        var safeName = Regex.Replace(TestContext.CurrentContext.Test.Name, @"[^\w\.\-]+", "_");
        if (safeName.Length > 100) safeName = safeName[..100];
        return Path.Combine(AppContext.BaseDirectory, Settings.ArtifactsDirectory, safeName);
    }
}
