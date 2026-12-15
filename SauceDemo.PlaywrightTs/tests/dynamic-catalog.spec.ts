import { test, expect } from '../src/fixtures/test';
import { allProductNames } from '../src/models/product';

// Menu → Dynamic Catalog: trzy warianty katalogu (Lazy Load, Spinner, Slider).
test.describe('Dynamic catalog', { tag: '@buttons' }, () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  test('lazy load loads more products on scroll', async ({ inventoryPage }) => {
    const catalog = await inventoryPage.header.menu.openLazyLoadCatalog();
    await expect(catalog.productName(0)).toBeVisible();
    const initiallyLoaded = await catalog.loadedProductNames.count();

    await catalog.scrollToPlaceholders();

    // Indeksy są kolejne, więc pojawienie się nazwy o kolejnym indeksie = doładowanie.
    // Aplikacja celowo opóźnia doładowanie (ok. 1-2 s), stąd dłuższy timeout.
    await expect(catalog.productName(initiallyLoaded)).toBeVisible({ timeout: 10_000 });
  });

  test('spinner shows all products after loading', async ({ inventoryPage }) => {
    const catalog = await inventoryPage.header.menu.openSpinnerCatalog();

    await expect(catalog.productNames).toHaveCount(allProductNames.length);
  });

  test('slider has a dot for every product', async ({ inventoryPage }) => {
    const slider = await inventoryPage.header.menu.openSliderCatalog();

    await expect(slider.dots).toHaveCount(allProductNames.length);
    await expect(slider.currentProductName).not.toBeEmpty();
  });

  for (const index of allProductNames.keys()) {
    test(`slider dot shows the selected product: ${index}`, async ({ page, inventoryPage }) => {
      await page.clock.install();
      const slider = await inventoryPage.header.menu.openSliderCatalog();
      await expect(slider.activeDot).toHaveCount(1);
      await slider.pauseAutoplay();

      // Jeśli wybrany slajd już jest aktywny, najpierw przechodzimy na odległy,
      // żeby kliknięcie naprawdę coś zmieniało.
      if ((await slider.getActiveIndex()) === index) {
        const other = (index + 3) % allProductNames.length;
        await slider.showProduct(other);
        await expect(slider.dot(other)).toHaveAttribute('aria-current', 'true');
      }
      const expectedName = await slider.getDotProductName(index);

      await slider.showProduct(index);

      await expect(slider.currentProductName).toHaveText(expectedName);
      await expect(slider.dot(index)).toHaveAttribute('aria-current', 'true');
    });
  }
});
