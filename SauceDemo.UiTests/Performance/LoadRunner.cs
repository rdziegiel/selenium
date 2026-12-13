using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

using System.Diagnostics;

namespace SauceDemo.UiTests.Performance;

/// <summary>
/// Uruchamia scenariusz dla wielu równoczesnych wirtualnych użytkowników.
/// Użytkownicy są rozkładani na kilka procesów Chromium (BrowserInstances). Każdy przebieg
/// scenariusza dostaje nowy kontekst przeglądarki, czyli czystą sesję jak nowy użytkownik.
/// </summary>
public sealed class LoadRunner(PerformanceSettings settings, string baseUrl)
{
    public async Task<LoadTestResult> RunAsync(
        string name, int users, int iterationsPerUser, TimeSpan rampUp, Func<VirtualUser, Task> scenario)
    {
        var metrics = new MetricsCollector();
        var host = new Uri(baseUrl).Host;
        var expected = users * iterationsPerUser;
        var completed = 0;

        TestContext.Progress.WriteLine(
            $"[{name}] start: {users} użytkowników × {iterationsPerUser} przebiegów, ramp-up {rampUp.TotalSeconds:0} s");

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        var browserCount = Math.Clamp(settings.BrowserInstances, 1, users);
        var launchOptions = new BrowserTypeLaunchOptions
        {
            Headless = !settings.Headed,
            SlowMo = settings.SlowMoMs,
            Channel = string.IsNullOrWhiteSpace(settings.BrowserChannel) ? null : settings.BrowserChannel
        };
        if (settings.IsDemoMode)
        {
            TestContext.Progress.WriteLine(
                $"[{name}] TRYB POKAZOWY (okna: {settings.Headed}, SlowMo: {settings.SlowMoMs} ms, " +
                $"przeglądarka: {launchOptions.Channel ?? "chromium"}) - czasy nie są miarodajne, progi czasowe pominięte");
        }

        var browsers = await Task.WhenAll(Enumerable.Range(0, browserCount)
            .Select(_ => playwright.Chromium.LaunchAsync(launchOptions)));

        var startedAt = DateTimeOffset.UtcNow;
        var clock = Stopwatch.StartNew();
        try
        {
            var userTasks = Enumerable.Range(1, users).Select(async userId =>
            {
                // Równomierny start użytkowników w czasie ramp-up.
                var delay = users > 1 ? rampUp * (userId - 1) / users : TimeSpan.Zero;
                await Task.Delay(delay);

                var browser = browsers[(userId - 1) % browserCount];
                for (var iteration = 1; iteration <= iterationsPerUser; iteration++)
                {
                    await RunIterationAsync(browser, userId, iteration, scenario, metrics, host);

                    var done = Interlocked.Increment(ref completed);
                    if (done % 10 == 0 || done == expected)
                    {
                        TestContext.Progress.WriteLine($"[{name}] ukończone przebiegi: {done}/{expected}");
                    }
                }
            });

            await Task.WhenAll(userTasks);
        }
        finally
        {
            clock.Stop();
            foreach (var browser in browsers)
            {
                await browser.CloseAsync();
            }
        }

        return new LoadTestResult(name, users, iterationsPerUser, rampUp, browserCount, startedAt, clock.Elapsed, metrics);
    }

    private async Task RunIterationAsync(
        IBrowser browser, int userId, int iteration, Func<VirtualUser, Task> scenario, MetricsCollector metrics, string host)
    {
        var total = Stopwatch.StartNew();
        IBrowserContext? context = null;
        VirtualUser? user = null;
        try
        {
            context = await browser.NewContextAsync(new()
            {
                BaseURL = baseUrl,
                ViewportSize = new ViewportSize { Width = 1366, Height = 768 },
                Locale = "en-US"
            });
            context.SetDefaultTimeout(settings.ActionTimeoutMs);
            context.SetDefaultNavigationTimeout(settings.ActionTimeoutMs);
            TrackHttp(context, metrics, host);

            var page = await context.NewPageAsync();
            user = new VirtualUser(userId, iteration, page, metrics, settings);

            await scenario(user);
            metrics.AddJourney(new JourneySample(userId, iteration, true, user.ActiveMs, total.Elapsed.TotalMilliseconds, null));
        }
        catch (Exception ex)
        {
            metrics.AddJourney(new JourneySample(
                userId, iteration, false, user?.ActiveMs ?? 0, total.Elapsed.TotalMilliseconds, ex.Message));
            TestContext.Progress.WriteLine($"  ! VU{userId:00} przebieg {iteration}: {ex.Message.Split('\n')[0]}");
        }
        finally
        {
            if (context is not null)
            {
                await context.CloseAsync();
            }
        }
    }

    /// <summary>Liczy żądania i błędy HTTP tylko dla testowanej aplikacji (bez zewnętrznych usług, np. telemetrii).</summary>
    private static void TrackHttp(IBrowserContext context, MetricsCollector metrics, string host)
    {
        bool IsApp(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Host == host;

        context.Request += (_, request) =>
        {
            if (IsApp(request.Url)) metrics.CountRequest();
        };
        context.Response += (_, response) =>
        {
            if (IsApp(response.Url) && response.Status >= 400)
                metrics.CountFailure($"HTTP {response.Status} {new Uri(response.Url).AbsolutePath}");
        };
        context.RequestFailed += (_, request) =>
        {
            if (IsApp(request.Url))
                metrics.CountFailure($"{request.Failure} {new Uri(request.Url).AbsolutePath}");
        };
    }
}
