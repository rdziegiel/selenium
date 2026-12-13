using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using SauceDemo.UiTests.Base;
using SauceDemo.UiTests.Components;
using SauceDemo.UiTests.Config;
using SauceDemo.UiTests.Helpers;
using SauceDemo.UiTests.Models;
using SauceDemo.UiTests.Pages;

namespace SauceDemo.UiTests.Base;

/// <summary>
/// Baza dla testów wymagających zalogowanego użytkownika.
/// Kontekst startuje z zapisanym stanem sesji, a test od razu ląduje na liście produktów.
/// </summary>
public abstract class AuthenticatedTest : BaseTest
{
    protected InventoryPage Inventory { get; private set; } = null!;

    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.StorageStatePath = AuthState.StandardUser;
        return options;
    }

    [SetUp]
    public async Task OpenInventory()
    {
        Inventory = new InventoryPage(Page);
        await Inventory.OpenAsync();
    }
}
