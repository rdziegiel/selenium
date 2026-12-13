using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;
using SauceDemo.UiTests.Performance;

namespace SauceDemo.UiTests.Tests;

/// <summary>
/// Testy wydajnościowe: wielu równoczesnych użytkowników w prawdziwych przeglądarkach (bez okien).
/// [Explicit] - nie uruchamiają się przy zwykłym "dotnet test"; uruchom je jawnie:
///   dotnet test --filter "Category=performance"
/// [NonParallelizable] - działają same, żeby testy funkcjonalne nie zaburzały pomiarów.
/// Parametry i progi: sekcja "Performance" w appsettings.json.
/// </summary>
[TestFixture, Category("performance"), NonParallelizable]
[Explicit("Generuje obciążenie aplikacji. Uruchamiaj jawnie: dotnet test --filter Category=performance")]
public class PerformanceTests
{
    private static PerformanceSettings Perf => TestSettings.Current.Performance;

    private static LoadRunner CreateRunner() => new(Perf, TestSettings.Current.BaseUrl);

    [Test]
    public async Task ConcurrentUsers_CompletePurchaseJourney_WithinThresholds()
    {
        var runner = CreateRunner();

        // Punkt odniesienia: ten sam scenariusz dla jednego użytkownika, bez konkurencji.
        var baseline = await runner.RunAsync("baseline-single-user", users: 1, Perf.BaselineIterations,
            TimeSpan.Zero, UserJourneys.PurchaseAsync);

        var load = await runner.RunAsync("purchase-journey", Perf.VirtualUsers, Perf.IterationsPerUser,
            TimeSpan.FromSeconds(Perf.RampUpSeconds), UserJourneys.PurchaseAsync);

        PerformanceReport.Publish(load, Perf, baseline);
        AssertThresholds(load);
    }

    [Test]
    public async Task ConcurrentUsers_SpikeOnLoginPage_WithinThresholds()
    {
        // Nagły skok ruchu: wszyscy użytkownicy wchodzą na stronę w tej samej chwili (bez ramp-up).
        var load = await CreateRunner().RunAsync("login-page-spike", Perf.VirtualUsers, iterationsPerUser: 1,
            TimeSpan.Zero, UserJourneys.OpenLoginPageAsync);

        PerformanceReport.Publish(load, Perf);
        AssertThresholds(load);
    }

    private static void AssertThresholds(LoadTestResult result)
    {
        Assert.That(result.JourneysTotal, Is.EqualTo(result.Users * result.IterationsPerUser),
            "Nie wszystkie przebiegi scenariusza zostały zarejestrowane.");

        Assert.Multiple(() =>
        {
            // Progi czasowe pominięte w trybie pokazowym (Headed / SlowMoMs) - sprawdzane są tylko błędy.
            foreach (var check in PerformanceReport.Evaluate(result, Perf).Where(c => !c.Skipped))
            {
                Assert.That(check.Passed, Is.True,
                    $"{check.Name}: wynik {check.Actual}, próg {check.Threshold}");
            }
        });
    }
}
