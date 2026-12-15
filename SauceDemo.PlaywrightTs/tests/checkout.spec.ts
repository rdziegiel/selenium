import { readFile } from 'node:fs/promises';
import { test, expect } from '../src/fixtures/test';
import { validCheckoutInfo } from '../src/models/checkoutInfo';
import { toPriceText } from '../src/helpers/strings';
import { allProductNames, productNames } from '../src/models/product';
import type { CheckoutOverviewPage } from '../src/pages/CheckoutOverviewPage';
import type { InventoryPage } from '../src/pages/InventoryPage';

async function goToCheckoutInformation(inventoryPage: InventoryPage, productName: string) {
  await inventoryPage.addToCart(productName);
  const cart = await inventoryPage.header.openCart();
  return cart.checkout();
}

/** Suma cen produktów (z listy produktów) w centach, żeby uniknąć błędów zaokrągleń liczb zmiennoprzecinkowych. */
async function getSubtotalInCents(inventoryPage: InventoryPage, names: string[]): Promise<number> {
  const selected = (await inventoryPage.getProducts()).filter((p) => names.includes(p.name));
  expect(selected).toHaveLength(names.length);
  return selected.reduce((sum, p) => sum + Math.round(p.price * 100), 0);
}

/** Podatek wynosi 8% sumy, zaokrąglony do centa. */
async function expectTotals(overview: CheckoutOverviewPage, subtotalInCents: number): Promise<void> {
  const taxInCents = Math.round((subtotalInCents * 8) / 100);
  await expect(overview.subtotal).toHaveText(`Item total: ${toPriceText(subtotalInCents / 100)}`);
  await expect(overview.tax).toHaveText(`Tax: ${toPriceText(taxInCents / 100)}`);
  await expect(overview.total).toHaveText(`Total: ${toPriceText((subtotalInCents + taxInCents) / 100)}`);
}

test.describe('Checkout', () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  test('user can complete checkout', { tag: '@smoke' }, async ({ inventoryPage }) => {
    const information = await goToCheckoutInformation(inventoryPage, productNames.backpack);

    const overview = await information.continueWith(validCheckoutInfo);

    await expect(overview.itemNames).toHaveText([productNames.backpack]);
    await expect(overview.subtotal).toContainText('$29.99');
    await expect(overview.tax).toContainText('$2.40');
    await expect(overview.total).toContainText('$32.39');

    const complete = await overview.finish();

    await expect(complete.header).toHaveText('Thank you for your order!');
  });

  const carts = [
    { description: 'one product', names: [productNames.bikeLight] },
    { description: 'three products', names: [productNames.bikeLight, productNames.boltTShirt, productNames.onesie] },
    { description: 'all products', names: allProductNames },
  ];

  for (const { description, names } of carts) {
    test(`totals match the products in the cart: ${description}`, async ({ inventoryPage }) => {
      const subtotalInCents = await getSubtotalInCents(inventoryPage, names);
      for (const name of names) {
        await inventoryPage.addToCart(name);
      }
      const cart = await inventoryPage.header.openCart();
      const information = await cart.checkout();

      const overview = await information.continueWith(validCheckoutInfo);

      await expect(overview.itemNames).toHaveText(names);
      await expectTotals(overview, subtotalInCents);
    });
  }

  test('totals exclude a product removed from the cart', async ({ inventoryPage }) => {
    const subtotalInCents = await getSubtotalInCents(inventoryPage, [productNames.bikeLight]);
    await inventoryPage.addToCart(productNames.backpack);
    await inventoryPage.addToCart(productNames.bikeLight);
    const cart = await inventoryPage.header.openCart();
    await cart.remove(productNames.backpack);
    const information = await cart.checkout();

    const overview = await information.continueWith(validCheckoutInfo);

    await expect(overview.itemNames).toHaveText([productNames.bikeLight]);
    await expectTotals(overview, subtotalInCents);
  });

  const incompleteForms = [
    { firstName: '', lastName: 'Kowalski', postalCode: '30-001', error: 'First Name is required' },
    { firstName: 'Jan', lastName: '', postalCode: '30-001', error: 'Last Name is required' },
    { firstName: 'Jan', lastName: 'Kowalski', postalCode: '', error: 'Postal Code is required' },
  ];

  for (const { error, ...info } of incompleteForms) {
    test(`incomplete form shows validation error: ${error}`, async ({ inventoryPage }) => {
      const information = await goToCheckoutInformation(inventoryPage, productNames.backpack);

      await information.fill(info);
      await information.submit();

      await expect(information.errorMessage).toContainText(error);
    });
  }

  test('error close button hides the validation error', { tag: '@buttons' }, async ({ inventoryPage }) => {
    const information = await goToCheckoutInformation(inventoryPage, productNames.backpack);
    await information.submit();
    await expect(information.errorMessage).toBeVisible();

    await information.closeError();

    await expect(information.errorMessage).toBeHidden();
  });

  test('cancel on information returns to the cart', { tag: '@buttons' }, async ({ inventoryPage }) => {
    const information = await goToCheckoutInformation(inventoryPage, productNames.backpack);

    const cart = await information.cancel();

    await expect(cart.itemNames).toHaveText([productNames.backpack]);
  });

  test('cancel on overview returns to the inventory and keeps the cart', { tag: '@buttons' }, async ({ inventoryPage }) => {
    const information = await goToCheckoutInformation(inventoryPage, productNames.backpack);
    const overview = await information.continueWith(validCheckoutInfo);

    const inventory = await overview.cancel();

    await expect(inventory.title).toHaveText('Products');
    await expect(inventory.header.cartBadge).toHaveText('1');
  });

  test('generate PDF order downloads a PDF receipt', { tag: '@buttons' }, async ({ inventoryPage }) => {
    const information = await goToCheckoutInformation(inventoryPage, productNames.backpack);
    const overview = await information.continueWith(validCheckoutInfo);
    const complete = await overview.finish();

    const download = await complete.generatePdfOrder();

    expect(download.suggestedFilename()).toMatch(/^swag-labs-order-.+\.pdf$/);
    const content = await readFile(await download.path());
    expect.soft(content.length, 'PDF jest podejrzanie mały').toBeGreaterThan(1000);
    expect.soft(content.toString('latin1', 0, 5), 'To nie jest plik PDF').toBe('%PDF-');
  });

  test('back home after an order returns to the inventory with an empty cart', { tag: '@buttons' }, async ({ inventoryPage }) => {
    const information = await goToCheckoutInformation(inventoryPage, productNames.backpack);
    const overview = await information.continueWith(validCheckoutInfo);
    const complete = await overview.finish();

    const inventory = await complete.backToProducts();

    await expect(inventory.title).toHaveText('Products');
    await expect(inventory.header.cartBadge).toBeHidden();
  });
});
