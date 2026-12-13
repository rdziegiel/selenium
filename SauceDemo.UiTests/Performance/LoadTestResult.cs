using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Performance;

/// <summary>Statystyki czasów (ms) z udanych pomiarów. Null, gdy nie ma żadnego udanego pomiaru.</summary>
public sealed record TimingStatistics(
    string Name, int Count, int Errors, double? MinMs, double? AvgMs, double? P50Ms, double? P90Ms, double? P95Ms, double? MaxMs)
{
    public static TimingStatistics From(string name, IEnumerable<double> successfulDurations, int errors)
    {
        var sorted = successfulDurations.Order().ToArray();
        if (sorted.Length == 0)
        {
            return new TimingStatistics(name, 0, errors, null, null, null, null, null, null);
        }

        return new TimingStatistics(
            name, sorted.Length, errors,
            sorted[0], sorted.Average(), Percentile(sorted, 50), Percentile(sorted, 90), Percentile(sorted, 95), sorted[^1]);
    }

    /// <summary>Percentyl metodą najbliższej rangi (bez interpolacji).</summary>
    private static double Percentile(double[] sorted, double percent)
    {
        var rank = (int)Math.Ceiling(percent / 100 * sorted.Length);
        return sorted[Math.Clamp(rank - 1, 0, sorted.Length - 1)];
    }
}

/// <summary>Wynik jednego uruchomienia obciążenia wraz z wyliczonymi statystykami.</summary>
public sealed class LoadTestResult(
    string name, int users, int iterationsPerUser, TimeSpan rampUp, int browserInstances,
    DateTimeOffset startedAt, TimeSpan duration, MetricsCollector metrics)
{
    public string Name { get; } = name;
    public int Users { get; } = users;
    public int IterationsPerUser { get; } = iterationsPerUser;
    public TimeSpan RampUp { get; } = rampUp;
    public int BrowserInstances { get; } = browserInstances;
    public DateTimeOffset StartedAt { get; } = startedAt;
    public TimeSpan Duration { get; } = duration;
    public MetricsCollector Metrics { get; } = metrics;

    public int JourneysTotal => Metrics.Journeys.Count;
    public int JourneysFailed => Metrics.Journeys.Count(j => !j.Success);

    public double JourneyErrorRatePercent => JourneysTotal == 0 ? 100 : 100.0 * JourneysFailed / JourneysTotal;

    public double HttpErrorRatePercent =>
        Metrics.HttpRequests == 0 ? 0 : 100.0 * Metrics.HttpFailures / Metrics.HttpRequests;

    /// <summary>Udane przebiegi scenariusza na minutę.</summary>
    public double ThroughputPerMinute =>
        Duration.TotalMinutes <= 0 ? 0 : (JourneysTotal - JourneysFailed) / Duration.TotalMinutes;

    /// <summary>Statystyki kroków w kolejności ich nazw (kroki są numerowane: "01 ...", "02 ...").</summary>
    public IReadOnlyList<TimingStatistics> StepStatistics =>
        Metrics.Steps
            .GroupBy(s => s.Step)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => TimingStatistics.From(
                g.Key, g.Where(s => s.Success).Select(s => s.DurationMs), g.Count(s => !s.Success)))
            .ToList();

    public IReadOnlyList<TimingStatistics> NavigationStatistics =>
    [
        TimingStatistics.From("TTFB (pierwszy bajt)", Metrics.Navigations.Select(n => n.TtfbMs), 0),
        TimingStatistics.From("DOMContentLoaded", Metrics.Navigations.Select(n => n.DomContentLoadedMs), 0),
        TimingStatistics.From("Load (pełne załadowanie)", Metrics.Navigations.Select(n => n.LoadMs), 0)
    ];

    /// <summary>Cały scenariusz: suma kroków bez think time, tylko udane przebiegi.</summary>
    public TimingStatistics JourneyStatistics =>
        TimingStatistics.From("Cały scenariusz (bez think time)",
            Metrics.Journeys.Where(j => j.Success).Select(j => j.ActiveMs), JourneysFailed);

    public TimingStatistics? PageLoad => NavigationStatistics[2].Count > 0 ? NavigationStatistics[2] : null;
}
