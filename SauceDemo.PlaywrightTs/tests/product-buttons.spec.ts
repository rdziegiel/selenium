import { test, expect } from '../src/fixtures/test';
import { allProductNames } from '../src/models/product';

// Przyciski i linki każdego produktu na liście: Add to cart / Remove, nazwa, obrazek.
test.describe('Product buttons', { tag: '@buttons' }, () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  for (const productName of allProductNames) {
    test(`add to cart and remove toggle button and badge: ${productName}`, async ({ inventoryPage }) => {
      const badge = inventoryPage.header.cartBadge;

      await inventoryPage.addToCart(productName);

      await expect(inventoryPage.removeButton(productName)).toBeVisible();
      await expect(inventoryPage.addToCartButton(productName)).toBeHidden();
      await expect(badge).toHaveText('1');

      await inventoryPage.removeFromCart(productName);

      await expect(inventoryPage.addToCartButton(productName)).toBeVisible();
      await expect(inventoryPage.removeButton(productName)).toBeHidden();
      await expect(badge).toBeHidden();
    });

    test(`product name opens product details: ${productName}`, async ({ inventoryPage }) => {
      const details = await inventoryPage.openProduct(productName);

      await expect(details.name).toHaveText(productName);
    });

    test(`product image opens product details: ${productName}`, async ({ inventoryPage }) => {
      const details = await inventoryPage.openProductByImage(productName);

      await expect(details.name).toHaveText(productName);
    });
  }

  test('all products can be added to the cart', { tag: '@smoke' }, async ({ inventoryPage }) => {
    for (const productName of allProductNames) {
      await inventoryPage.addToCart(productName);
    }

    await expect(inventoryPage.header.cartBadge).toHaveText(String(allProductNames.length));

    const cart = await inventoryPage.header.openCart();

    await expect(cart.itemNames).toHaveText(allProductNames);
  });
});
