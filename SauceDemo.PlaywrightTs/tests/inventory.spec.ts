import { test, expect } from '../src/fixtures/test';
import { toPriceText } from '../src/helpers/strings';
import { SortOption } from '../src/models/sortOption';

test.describe('Inventory', () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  test('shows all products', { tag: '@smoke' }, async ({ inventoryPage }) => {
    await expect(inventoryPage.title).toHaveText('Products');
    await expect(inventoryPage.items).toHaveCount(6);
  });

  for (const option of [SortOption.NameAscending, SortOption.NameDescending]) {
    test(`sort by name (${option}) orders products`, async ({ inventoryPage }) => {
      const names = (await inventoryPage.getProducts()).map((p) => p.name);
      const ascending = [...names].sort(); // porządek po kodach znaków, jak StringComparer.Ordinal
      const expected = option === SortOption.NameAscending ? ascending : ascending.reverse();

      await inventoryPage.sortBy(option);

      await expect(inventoryPage.itemNames).toHaveText(expected);
    });
  }

  for (const option of [SortOption.PriceAscending, SortOption.PriceDescending]) {
    test(`sort by price (${option}) orders products`, async ({ inventoryPage }) => {
      const prices = (await inventoryPage.getProducts()).map((p) => p.price);
      const ascending = [...prices].sort((a, b) => a - b);
      const expected = option === SortOption.PriceAscending ? ascending : ascending.reverse();

      await inventoryPage.sortBy(option);

      await expect(inventoryPage.itemPrices).toHaveText(expected.map(toPriceText));
    });
  }
});
