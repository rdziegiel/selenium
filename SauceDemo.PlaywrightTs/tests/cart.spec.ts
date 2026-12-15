import { test, expect } from '../src/fixtures/test';
import { productNames } from '../src/models/product';
import { users } from '../src/models/user';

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

  test('cart badge and buttons survive a page reload', async ({ page, inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);
    await expect(inventoryPage.header.cartBadge).toHaveText('1');

    await page.reload();

    await expect(inventoryPage.header.cartBadge).toHaveText('1');
    await expect(inventoryPage.removeButton(productNames.backpack)).toBeVisible();
  });

  test('cart contents survive a page reload', async ({ page, inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);
    await inventoryPage.addToCart(productNames.bikeLight);
    const cart = await inventoryPage.header.openCart();

    await page.reload();

    await expect(cart.itemNames).toHaveText([productNames.backpack, productNames.bikeLight]);
  });

  test('cart contents survive logging out and back in', async ({ inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);
    const login = await inventoryPage.header.logout();

    const inventory = await login.loginAs(users.standard);

    await expect(inventory.header.cartBadge).toHaveText('1');
    const cart = await inventory.header.openCart();
    await expect(cart.itemNames).toHaveText([productNames.backpack]);
  });

  test('product added in the inventory can be removed in details', async ({ inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);

    const details = await inventoryPage.openProduct(productNames.backpack);

    await expect(details.removeButton).toBeVisible();
    await expect(details.addToCartButton).toBeHidden();
  });

  test('product removed in details can be added again in the inventory', async ({ inventoryPage }) => {
    await inventoryPage.addToCart(productNames.backpack);
    const details = await inventoryPage.openProduct(productNames.backpack);
    await details.removeFromCart();

    const inventory = await details.backToProducts();

    await expect(inventory.addToCartButton(productNames.backpack)).toBeVisible();
    await expect(inventory.removeButton(productNames.backpack)).toBeHidden();
    await expect(inventory.header.cartBadge).toBeHidden();
  });

  test('continue shopping returns to the inventory', async ({ inventoryPage }) => {
    const cart = await inventoryPage.header.openCart();

    const inventory = await cart.continueShopping();

    await expect(inventory.title).toHaveText('Products');
  });
});
