import type { Locator } from '@playwright/test';
import { BasePage } from './BasePage';
import { CheckoutInformationPage } from './CheckoutInformationPage';
import { InventoryPage } from './InventoryPage';
import { HeaderComponent } from '../components/HeaderComponent';
import { toSlug } from '../helpers/strings';

export class CartPage extends BasePage {
  readonly relativeUrl = '/cart.html';

  readonly header = new HeaderComponent(this.page);
  readonly items = this.testId('inventory-item');
  readonly itemNames = this.testId('inventory-item-name');

  item(productName: string): Locator {
    return this.items.filter({ hasText: productName });
  }

  async remove(productName: string): Promise<void> {
    await this.testId(`remove-${toSlug(productName)}`).click();
  }

  async checkout(): Promise<CheckoutInformationPage> {
    await this.testId('checkout').click();
    const next = new CheckoutInformationPage(this.page);
    await next.expectLoaded();
    return next;
  }

  async continueShopping(): Promise<InventoryPage> {
    await this.testId('continue-shopping').click();
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }
}
