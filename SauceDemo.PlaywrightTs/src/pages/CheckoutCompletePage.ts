import { BasePage } from './BasePage';
import { InventoryPage } from './InventoryPage';

export class CheckoutCompletePage extends BasePage {
  readonly relativeUrl = '/checkout-complete.html';

  readonly header = this.testId('complete-header');

  async backToProducts(): Promise<InventoryPage> {
    await this.testId('back-to-products').click();
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }
}
