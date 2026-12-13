import { test, expect } from '../src/fixtures/test';
import { validCheckoutInfo } from '../src/models/checkoutInfo';
import { productNames } from '../src/models/product';
import type { InventoryPage } from '../src/pages/InventoryPage';

async function goToCheckoutInformation(inventoryPage: InventoryPage, productName: string) {
  await inventoryPage.addToCart(productName);
  const cart = await inventoryPage.header.openCart();
  return cart.checkout();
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
    await expect(overview.total).toContainText('$32.39');

    const complete = await overview.finish();

    await expect(complete.header).toHaveText('Thank you for your order!');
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
});
