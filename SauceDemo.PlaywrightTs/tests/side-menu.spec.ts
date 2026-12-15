import { test, expect } from '../src/fixtures/test';
import { stubExternalSite } from '../src/helpers/network';
import { productNames } from '../src/models/product';

test.describe('Side menu', { tag: '@buttons' }, () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  test('open menu shows all menu items', { tag: '@smoke' }, async ({ inventoryPage }) => {
    const { menu } = inventoryPage.header;

    await menu.open();

    await expect(menu.panel).toHaveAttribute('aria-hidden', 'false');
    await expect(menu.allItemsLink).toBeVisible();
    await expect(menu.dynamicCatalogLink).toBeVisible();
    await expect(menu.aboutLink).toBeVisible();
    await expect(menu.logoutLink).toBeVisible();
    await expect(menu.resetAppStateLink).toBeVisible();
    await expect(menu.closeButton).toBeVisible();
  });

  test('close menu hides the menu', async ({ inventoryPage }) => {
    const { menu } = inventoryPage.header;
    await menu.open();

    await menu.close();

    await expect(menu.panel).toHaveAttribute('aria-hidden', 'true');
    await expect(menu.logoutLink).toBeHidden();
  });

  test('all items from the cart returns to the inventory', async ({ inventoryPage }) => {
    const cart = await inventoryPage.header.openCart();

    const inventory = await cart.header.menu.goToAllItems();

    await expect(inventory.title).toHaveText('Products');
  });

  test('dynamic catalog toggles the submenu', async ({ inventoryPage }) => {
    const { menu } = inventoryPage.header;

    await menu.toggleDynamicCatalog();

    await expect(menu.dynamicCatalogLink).toHaveAttribute('aria-expanded', 'true');
    await expect(menu.lazyLoadLink).toBeVisible();
    await expect(menu.spinnerLink).toBeVisible();
    await expect(menu.sliderLink).toBeVisible();

    await menu.toggleDynamicCatalog();

    await expect(menu.dynamicCatalogLink).toHaveAttribute('aria-expanded', 'false');
    await expect(menu.dynamicCatalogSubmenu).toBeHidden();
  });

  test('about opens the Sauce Labs website', async ({ page, context, inventoryPage }) => {
    await stubExternalSite(context, /^https:\/\/saucelabs\.com\//);

    await inventoryPage.header.menu.clickAbout();

    await expect(page).toHaveURL('https://saucelabs.com/');
  });

  test('reset app state clears the cart badge', async ({ inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);
    await inventoryPage.addToCart(productNames.bikeLight);
    await expect(inventoryPage.header.cartBadge).toHaveText('2');

    await inventoryPage.header.menu.resetAppState();

    await expect(inventoryPage.header.cartBadge).toBeHidden();
  });

  // Błąd aplikacji (stan na 2026-12-13): po "Reset App State" przyciski produktów nadal pokazują "Remove",
  // choć koszyk jest pusty. Poprawny stan ("Add to cart") pojawia się dopiero po przeładowaniu strony.
  // Test opisuje oczekiwane zachowanie; od podanej daty uruchomi się znowu i pokaże, czy błąd naprawiono
  // (odpowiednik [Ignore(Until = "2027-03-31")] z wersji C#).
  test('reset app state restores add to cart buttons', { tag: '@known-bug' }, async ({ inventoryPage }) => {
    test.skip(
      Date.now() < Date.parse('2027-03-31'),
      "Błąd aplikacji: Reset App State nie przywraca przycisków 'Add to cart' bez przeładowania strony",
    );
    await inventoryPage.addToCart(productNames.backpack);

    await inventoryPage.header.menu.resetAppState();

    await expect(inventoryPage.addToCartButton(productNames.backpack)).toBeVisible();
    await expect(inventoryPage.removeButton(productNames.backpack)).toBeHidden();
  });
});
