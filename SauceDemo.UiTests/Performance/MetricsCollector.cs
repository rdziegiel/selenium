using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

using System.Collections.Concurrent;

namespace SauceDemo.UiTests.Performance;

/// <summary>Pomiar jednego kroku scenariusza jednego użytkownika.</summary>
public sealed record StepSample(
    string Step, int User, int Iteration, DateTimeOffset StartedAt, double DurationMs, bool Success, string? Error);

/// <summary>Czasy ładowania dokumentu z Navigation Timing API (od początku nawigacji).</summary>
public sealed record NavigationSample(int User, int Iteration, double TtfbMs, double DomContentLoadedMs, double LoadMs);

/// <summary>Wynik całego przebiegu scenariusza. ActiveMs = suma kroków (bez think time).</summary>
public sealed record JourneySample(int User, int Iteration, bool Success, double ActiveMs, double TotalMs, string? Error);

/// <summary>
/// Zbiera pomiary ze wszystkich wirtualnych użytkowników. Bezpieczny wielowątkowo:
/// użytkownicy działają równolegle i zapisują wyniki jednocześnie.
/// </summary>
public sealed class MetricsCollector
{
    private readonly ConcurrentQueue<StepSample> _steps = new();
    private readonly ConcurrentQueue<NavigationSample> _navigations = new();
    private readonly ConcurrentQueue<JourneySample> _journeys = new();
    private readonly ConcurrentDictionary<string, int> _httpErrors = new();
    private int _httpRequests;
    private int _httpFailures;

    public IReadOnlyCollection<StepSample> Steps => _steps;
    public IReadOnlyCollection<NavigationSample> Navigations => _navigations;
    public IReadOnlyCollection<JourneySample> Journeys => _journeys;
    public IReadOnlyDictionary<string, int> HttpErrors => _httpErrors;
    public int HttpRequests => _httpRequests;
    public int HttpFailures => _httpFailures;

    public void AddStep(StepSample sample) => _steps.Enqueue(sample);
    public void AddNavigation(NavigationSample sample) => _navigations.Enqueue(sample);
    public void AddJourney(JourneySample sample) => _journeys.Enqueue(sample);

    public void CountRequest() => Interlocked.Increment(ref _httpRequests);

    /// <summary>Odpowiedź 4xx/5xx albo żądanie zerwane (timeout, reset połączenia).</summary>
    public void CountFailure(string description)
    {
        Interlocked.Increment(ref _httpFailures);
        _httpErrors.AddOrUpdate(description, 1, (_, count) => count + 1);
    }
}
