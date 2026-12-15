import { test, expect } from '../src/fixtures/test';
import { toPriceText } from '../src/helpers/strings';
import { productNames } from '../src/models/product';

test.describe('Product details', () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  const products = [
    { productName: productNames.backpack, tag: ['@smoke'] },
    { productName: productNames.bikeLight, tag: [] },
    { productName: productNames.boltTShirt, tag: [] },
  ];

  for (const { productName, tag } of products) {
    test(`details show the same name and price as the inventory: ${productName}`, { tag }, async ({ inventoryPage }) => {
      const matching = (await inventoryPage.getProducts()).filter((p) => p.name === productName);
      expect(matching).toHaveLength(1);
      const [product] = matching;

      const details = await inventoryPage.openProduct(productName);

      await expect(details.name).toHaveText(product.name);
      await expect(details.price).toHaveText(toPriceText(product.price));
      await expect(details.description).not.toBeEmpty();
    });
  }

  test('adding to the cart from details updates badge and button', async ({ inventoryPage }) => {
    const details = await inventoryPage.openProduct(productNames.backpack);

    await details.addToCart();

    await expect(details.header.cartBadge).toHaveText('1');
    await expect(details.removeButton).toBeVisible();
    await expect(details.addToCartButton).toBeHidden();
  });

  test('removing from the cart from details clears the badge', async ({ inventoryPage }) => {
    const details = await inventoryPage.openProduct(productNames.backpack);
    await details.addToCart();

    await details.removeFromCart();

    await expect(details.header.cartBadge).toBeHidden();
    await expect(details.addToCartButton).toBeVisible();
  });

  test('product added from details is visible in the cart', async ({ inventoryPage }) => {
    const details = await inventoryPage.openProduct(productNames.bikeLight);
    await details.addToCart();

    const cart = await details.header.openCart();

    await expect(cart.items).toHaveCount(1);
    await expect(cart.item(productNames.bikeLight)).toBeVisible();
  });

  test('back to products returns to the inventory', async ({ inventoryPage }) => {
    const details = await inventoryPage.openProduct(productNames.backpack);

    const inventory = await details.backToProducts();

    await expect(inventory.title).toHaveText('Products');
    await expect(inventory.items).toHaveCount(6);
  });
});
