using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

// Pełna równoległość: równolegle idą klasy testowe ORAZ testy wewnątrz jednej klasy
// (odpowiednik fullyParallel: true z wersji TypeScript).
[assembly: Parallelizable(ParallelScope.All)]

// Każdy test dostaje własną instancję klasy testowej. Bez tego testy jednej klasy
// działające równolegle dzieliłyby właściwości Page/Context/Inventory i nadpisywały je sobie.
// Konsekwencja: pola klasy testowej NIE przechodzą między testami - stan ustawiaj w [SetUp].
[assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]

// Liczba wątków roboczych NUnit (= maks. liczba testów naraz). Nadpisanie bez zmiany kodu:
// dotnet test -- NUnit.NumberOfTestWorkers=2
[assembly: LevelOfParallelism(4)]
