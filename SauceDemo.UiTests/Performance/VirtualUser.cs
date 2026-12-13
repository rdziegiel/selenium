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

/// <summary>Krok scenariusza się nie powiódł; przerywa bieżący przebieg użytkownika.</summary>
public sealed class StepFailedException(string step, Exception inner)
    : Exception($"Krok '{step}' nie powiódł się: {inner.Message}", inner)
{
    public string Step { get; } = step;
}

/// <summary>
/// Jeden wirtualny użytkownik w jednym przebiegu scenariusza: własny kontekst przeglądarki
/// (czysta sesja) i metody do mierzenia kroków.
/// </summary>
public sealed class VirtualUser(int id, int iteration, IPage page, MetricsCollector metrics, PerformanceSettings settings)
{
    public int Id { get; } = id;
    public int Iteration { get; } = iteration;
    public IPage Page { get; } = page;

    /// <summary>Suma czasów zmierzonych kroków (bez think time).</summary>
    public double ActiveMs { get; private set; }

    /// <summary>Mierzy krok. Porażka jest zapisywana i przerywa scenariusz (StepFailedException).</summary>
    public async Task<T> MeasureAsync<T>(string step, Func<Task<T>> action)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await action();
            stopwatch.Stop();
            Record(step, startedAt, stopwatch.Elapsed.TotalMilliseconds, error: null);
            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            Record(step, startedAt, stopwatch.Elapsed.TotalMilliseconds, FirstLine(ex.Message));
            throw new StepFailedException(step, ex);
        }
    }

    public Task MeasureAsync(string step, Func<Task> action) =>
        MeasureAsync(step, async () =>
        {
            await action();
            return true;
        });

    /// <summary>Czas namysłu użytkownika między krokami.</summary>
    public Task ThinkAsync() =>
        settings.ThinkTimeMs > 0 ? Task.Delay(settings.ThinkTimeMs) : Task.CompletedTask;

    /// <summary>
    /// Zapisuje czasy ładowania bieżącego dokumentu (Navigation Timing API).
    /// Ma sens tylko po pełnym przeładowaniu strony, a nie po przejściu wewnątrz aplikacji SPA.
    /// </summary>
    public async Task CaptureNavigationTimingAsync()
    {
        var timing = await Page.EvaluateAsync<double[]>(
            """
            () => {
              const n = performance.getEntriesByType('navigation')[0];
              return n ? [n.responseStart - n.startTime, n.domContentLoadedEventEnd - n.startTime, n.loadEventEnd - n.startTime]
                       : [-1, -1, -1];
            }
            """);

        if (timing[0] >= 0)
        {
            metrics.AddNavigation(new NavigationSample(Id, Iteration, timing[0], timing[1], timing[2]));
        }
    }

    private void Record(string step, DateTimeOffset startedAt, double durationMs, string? error)
    {
        if (error is null)
        {
            ActiveMs += durationMs;
        }

        metrics.AddStep(new StepSample(step, Id, Iteration, startedAt, durationMs, error is null, error));
    }

    private static string FirstLine(string message) =>
        message.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? message;
}
