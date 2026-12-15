import { test, expect } from '../src/fixtures/test';
import { productNames } from '../src/models/product';

test.describe('Cart', () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  test('added products are visible in the cart', { tag: '@smoke' }, async ({ inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);
    await inventoryPage.addToCart(productNames.bikeLight);

    const cart = await inventoryPage.header.openCart();

    await expect(cart.items).toHaveCount(2);
    await expect(cart.item(productNames.backpack)).toBeVisible();
    await expect(cart.item(productNames.bikeLight)).toBeVisible();
  });

  test('cart badge reflects adding and removing products', async ({ inventoryPage }) => {
    const badge = inventoryPage.header.cartBadge;

    await inventoryPage.addToCart(productNames.backpack);
    await expect(badge).toHaveText('1');

    await inventoryPage.addToCart(productNames.boltTShirt);
    await expect(badge).toHaveText('2');

    await inventoryPage.removeFromCart(productNames.backpack);
    await expect(badge).toHaveText('1');

    await inventoryPage.removeFromCart(productNames.boltTShirt);
    await expect(badge).toBeHidden();
  });

  test('removing a product in the cart updates the list', async ({ inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);
    await inventoryPage.addToCart(productNames.bikeLight);
    const cart = await inventoryPage.header.openCart();

    await cart.remove(productNames.backpack);

    await expect(cart.items).toHaveCount(1);
    await expect(cart.item(productNames.backpack)).toHaveCount(0);
  });

  test('product name in the cart opens product details', { tag: '@buttons' }, async ({ inventoryPage }) => {
    await inventoryPage.addToCart(productNames.bikeLight);
    const cart = await inventoryPage.header.openCart();

    const details = await cart.openProduct(productNames.bikeLight);

    await expect(details.name).toHaveText(productNames.bikeLight);
    await expect(details.removeButton).toBeVisible();
  });

  test('continue shopping returns to the inventory', async ({ inventoryPage }) => {
    const cart = await inventoryPage.header.openCart();

    const inventory = await cart.continueShopping();

    await expect(inventory.title).toHaveText('Products');
  });
});
