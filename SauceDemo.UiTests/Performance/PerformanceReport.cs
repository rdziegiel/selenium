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
using System.Text;
using System.Text.Json;

namespace SauceDemo.UiTests.Performance;

/// <summary>
/// Raport z testu wydajnościowego: tabela w konsoli oraz pliki .md (do czytania) i .json (surowe pomiary)
/// w katalogu artifacts/performance/, dołączane do wyniku testu.
/// </summary>
public static class PerformanceReport
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static void Publish(LoadTestResult result, PerformanceSettings settings, LoadTestResult? baseline = null)
    {
        var markdown = ToMarkdown(result, settings, baseline);
        TestContext.Progress.WriteLine();
        TestContext.Progress.WriteLine(markdown);

        var directory = Path.Combine(
            AppContext.BaseDirectory, TestSettings.Current.ArtifactsDirectory, settings.ReportDirectory);
        Directory.CreateDirectory(directory);
        var fileName = $"{result.Name}-{result.StartedAt.ToLocalTime():yyyyMMdd-HHmmss}";

        var markdownPath = Path.Combine(directory, fileName + ".md");
        File.WriteAllText(markdownPath, markdown, Encoding.UTF8);
        TestContext.AddTestAttachment(markdownPath, "Raport wydajnościowy");

        var jsonPath = Path.Combine(directory, fileName + ".json");
        File.WriteAllText(jsonPath, ToJson(result, settings, baseline), Encoding.UTF8);
        TestContext.AddTestAttachment(jsonPath, "Surowe pomiary");

        TestContext.Progress.WriteLine($"Raport: {markdownPath}");
    }

    public static string ToMarkdown(LoadTestResult result, PerformanceSettings settings, LoadTestResult? baseline)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Test wydajnościowy: {result.Name}");
        sb.AppendLine();
        if (settings.IsDemoMode)
        {
            sb.AppendLine($"> **Tryb pokazowy** (okna: {(settings.Headed ? "tak" : "nie")}, SlowMo: {settings.SlowMoMs} ms). " +
                          "Czasy są zawyżone przez rysowanie okien i spowolnienie; progi czasowe nie były oceniane.");
            sb.AppendLine();
        }
        sb.AppendLine("| Parametr | Wartość |");
        sb.AppendLine("|---|---|");
        sb.AppendLine($"| Aplikacja | {TestSettings.Current.BaseUrl} |");
        sb.AppendLine($"| Start | {result.StartedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss} |");
        sb.AppendLine($"| Użytkownicy równocześnie | {result.Users} |");
        sb.AppendLine($"| Przebiegi na użytkownika | {result.IterationsPerUser} |");
        sb.AppendLine($"| Ramp-up | {F(result.RampUp.TotalSeconds, "0")} s |");
        sb.AppendLine($"| Think time | {settings.ThinkTimeMs} ms |");
        var browserName = string.IsNullOrWhiteSpace(settings.BrowserChannel) ? "Chromium" : settings.BrowserChannel;
        sb.AppendLine($"| Procesy przeglądarki ({browserName}) / rdzenie CPU generatora | {result.BrowserInstances} / {Environment.ProcessorCount} |");
        sb.AppendLine($"| Czas trwania | {F(result.Duration.TotalSeconds, "0.0")} s |");
        sb.AppendLine($"| Przebiegi udane / wszystkie | {result.JourneysTotal - result.JourneysFailed} / {result.JourneysTotal} |");
        sb.AppendLine($"| Przepustowość | {F(result.ThroughputPerMinute)} przebiegów/min |");
        sb.AppendLine($"| Żądania HTTP (błędy) | {result.Metrics.HttpRequests} ({result.Metrics.HttpFailures}, {F(result.HttpErrorRatePercent, "0.00")} %) |");
        sb.AppendLine();

        sb.AppendLine("## Kroki scenariusza (ms)");
        sb.AppendLine();
        AppendTable(sb, result.StepStatistics.Append(result.JourneyStatistics), baseline);

        if (result.PageLoad is not null)
        {
            sb.AppendLine("## Ładowanie strony startowej, Navigation Timing (ms)");
            sb.AppendLine();
            AppendTable(sb, result.NavigationStatistics, baseline: null);
        }

        sb.AppendLine("## Progi");
        sb.AppendLine();
        sb.AppendLine("| Kryterium | Próg | Wynik | Status |");
        sb.AppendLine("|---|---|---|---|");
        foreach (var check in Evaluate(result, settings))
        {
            sb.AppendLine($"| {check.Name} | {check.Threshold} | {check.Actual} | {check.Status} |");
        }
        sb.AppendLine();

        if (result.Metrics.HttpErrors.Count > 0)
        {
            sb.AppendLine("## Błędy HTTP");
            sb.AppendLine();
            foreach (var (error, count) in result.Metrics.HttpErrors.OrderByDescending(e => e.Value).Take(20))
            {
                sb.AppendLine($"- {count}× {error}");
            }
            sb.AppendLine();
        }

        var failures = result.Metrics.Steps.Where(s => !s.Success).GroupBy(s => $"{s.Step}: {s.Error}").ToList();
        if (failures.Count > 0)
        {
            sb.AppendLine("## Nieudane kroki");
            sb.AppendLine();
            foreach (var group in failures.OrderByDescending(g => g.Count()).Take(20))
            {
                sb.AppendLine($"- {group.Count()}× {group.Key}");
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }

    /// <summary>Sprawdzenie progów, wspólne dla raportu i asercji w teście.</summary>
    public static IReadOnlyList<ThresholdCheck> Evaluate(LoadTestResult result, PerformanceSettings settings)
    {
        var checks = new List<ThresholdCheck>
        {
            new("Nieudane przebiegi scenariusza", $"≤ {F(settings.MaxErrorRatePercent)} %",
                $"{F(result.JourneyErrorRatePercent)} %", result.JourneyErrorRatePercent <= settings.MaxErrorRatePercent),
            new("Błędy HTTP aplikacji", $"≤ {F(settings.MaxErrorRatePercent)} %",
                $"{F(result.HttpErrorRatePercent, "0.00")} %", result.HttpErrorRatePercent <= settings.MaxErrorRatePercent)
        };

        foreach (var step in result.StepStatistics)
        {
            checks.Add(new($"p95: {step.Name}", $"≤ {F(settings.StepP95ThresholdMs)} ms", Ms(step.P95Ms) + " ms",
                step.P95Ms is not null && step.P95Ms <= settings.StepP95ThresholdMs, IsTiming: true));
        }

        if (result.PageLoad is { } load)
        {
            checks.Add(new("p95: pełne załadowanie strony", $"≤ {F(settings.PageLoadP95ThresholdMs)} ms", Ms(load.P95Ms) + " ms",
                load.P95Ms <= settings.PageLoadP95ThresholdMs, IsTiming: true));
        }

        // W trybie pokazowym czasy są zaburzone, więc progi czasowe nie są oceniane.
        if (settings.IsDemoMode)
        {
            checks = checks.Select(c => c.IsTiming ? c with { Skipped = true } : c).ToList();
        }

        return checks;
    }

    private static void AppendTable(StringBuilder sb, IEnumerable<TimingStatistics> rows, LoadTestResult? baseline)
    {
        var baselineSteps = baseline?.StepStatistics.Append(baseline.JourneyStatistics).ToDictionary(s => s.Name);
        var header = "| Krok | Próbki | Błędy | min | śr. | p50 | p90 | p95 | max |";
        var divider = "|---|---:|---:|---:|---:|---:|---:|---:|---:|";
        if (baselineSteps is not null)
        {
            header += " p50 1 użytk. | Spowolnienie p50 |";
            divider += "---:|---:|";
        }
        sb.AppendLine(header);
        sb.AppendLine(divider);

        foreach (var s in rows)
        {
            var line = $"| {s.Name} | {s.Count} | {s.Errors} | {Ms(s.MinMs)} | {Ms(s.AvgMs)} | {Ms(s.P50Ms)} | {Ms(s.P90Ms)} | {Ms(s.P95Ms)} | {Ms(s.MaxMs)} |";
            if (baselineSteps is not null)
            {
                var reference = baselineSteps.GetValueOrDefault(s.Name)?.P50Ms;
                var ratio = reference is > 0 && s.P50Ms is not null ? $"×{F(s.P50Ms.Value / reference.Value, "0.00")}" : "–";
                line += $" {Ms(reference)} | {ratio} |";
            }
            sb.AppendLine(line);
        }
        sb.AppendLine();
    }

    private static string ToJson(LoadTestResult result, PerformanceSettings settings, LoadTestResult? baseline) =>
        JsonSerializer.Serialize(new
        {
            result.Name,
            result.StartedAt,
            DurationSeconds = result.Duration.TotalSeconds,
            result.Users,
            result.IterationsPerUser,
            RampUpSeconds = result.RampUp.TotalSeconds,
            result.BrowserInstances,
            Settings = settings,
            Thresholds = Evaluate(result, settings),
            Steps = result.StepStatistics,
            Journey = result.JourneyStatistics,
            Navigation = result.NavigationStatistics,
            BaselineSteps = baseline?.StepStatistics,
            Http = new { result.Metrics.HttpRequests, result.Metrics.HttpFailures, Errors = result.Metrics.HttpErrors },
            Samples = new { result.Metrics.Steps, result.Metrics.Navigations, result.Metrics.Journeys }
        }, new JsonSerializerOptions { WriteIndented = true });

    private static string Ms(double? value) => value is null ? "–" : F(value.Value, "0");

    private static string F(double value, string format = "0.#") => value.ToString(format, Invariant);
}

/// <summary>Wynik sprawdzenia progu. Skipped = próg czasowy pominięty w trybie pokazowym.</summary>
public sealed record ThresholdCheck(
    string Name, string Threshold, string Actual, bool Passed, bool IsTiming = false, bool Skipped = false)
{
    public string Status => Skipped ? "pominięty (tryb pokazowy)" : Passed ? "OK" : "**PRZEKROCZONY**";
}
