using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Config;

/// <summary>
/// Ustawienia testów wydajnościowych (sekcja "Performance" w appsettings.json).
/// Nadpisanie zmienną środowiskową: TEST_Performance__VirtualUsers=10 (dwa podkreślniki = zagnieżdżenie).
/// </summary>
public sealed class PerformanceSettings
{
    /// <summary>Liczba równoczesnych wirtualnych użytkowników.</summary>
    public int VirtualUsers { get; set; } = 50;

    /// <summary>Ile razy każdy użytkownik przechodzi scenariusz (każdy przebieg w nowym, czystym kontekście).</summary>
    public int IterationsPerUser { get; set; } = 1;

    /// <summary>Czas, w jakim startują kolejni użytkownicy (0 = wszyscy naraz).</summary>
    public int RampUpSeconds { get; set; } = 10;

    /// <summary>Przerwa między krokami, symulująca czas namysłu użytkownika. Nie wlicza się do czasów kroków.</summary>
    public int ThinkTimeMs { get; set; } = 500;

    /// <summary>Liczba procesów Chromium, między które rozkładani są użytkownicy.</summary>
    public int BrowserInstances { get; set; } = 5;

    /// <summary>Przebiegi pojedynczego użytkownika przed testem obciążeniowym (punkt odniesienia).</summary>
    public int BaselineIterations { get; set; } = 3;

    /// <summary>Timeout pojedynczej akcji i nawigacji pod obciążeniem.</summary>
    public float ActionTimeoutMs { get; set; } = 30_000;

    /// <summary>Próg: maksymalny odsetek nieudanych przebiegów scenariusza oraz nieudanych żądań HTTP.</summary>
    public double MaxErrorRatePercent { get; set; } = 1;

    /// <summary>Próg: p95 czasu każdego kroku scenariusza.</summary>
    public double StepP95ThresholdMs { get; set; } = 3_000;

    /// <summary>Próg: p95 pełnego załadowania strony (zdarzenie load z Navigation Timing).</summary>
    public double PageLoadP95ThresholdMs { get; set; } = 5_000;

    /// <summary>
    /// Tryb pokazowy: okna przeglądarek są widoczne. Zaburza pomiary (rysowanie okien obciąża komputer),
    /// dlatego progi czasowe nie są wtedy sprawdzane - tylko błędy.
    /// </summary>
    public bool Headed { get; set; }

    /// <summary>Spowolnienie każdej akcji w ms, żeby dało się śledzić kroki wzrokiem (wymusza tryb pokazowy).</summary>
    public int SlowMoMs { get; set; }

    /// <summary>
    /// Przeglądarka zainstalowana w systemie zamiast Chromium z Playwright: "chrome", "msedge".
    /// Pusta wartość = Chromium z Playwright. Używany jest tymczasowy profil, nie Twój profil z zakładkami.
    /// </summary>
    public string BrowserChannel { get; set; } = "";

    /// <summary>Pomiary zaburzone przez tryb pokazowy - progi czasowe nie są sprawdzane.</summary>
    public bool IsDemoMode => Headed || SlowMoMs > 0;

    /// <summary>Podkatalog raportów w katalogu artefaktów.</summary>
    public string ReportDirectory { get; set; } = "performance";
}
