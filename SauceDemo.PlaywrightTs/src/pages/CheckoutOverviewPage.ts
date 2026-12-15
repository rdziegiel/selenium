import { BasePage } from './BasePage';
import { CheckoutCompletePage } from './CheckoutCompletePage';
import { InventoryPage } from './InventoryPage';

export class CheckoutOverviewPage extends BasePage {
  readonly relativeUrl = '/checkout-step-two.html';

  readonly itemNames = this.testId('inventory-item-name');
  readonly subtotal = this.testId('subtotal-label');
  readonly tax = this.testId('tax-label');
  readonly total = this.testId('total-label');

  /** "Cancel" na podsumowaniu wraca do listy produktów (koszyk zostaje). */
  async cancel(): Promise<InventoryPage> {
    await this.testId('cancel').click();
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }

  async finish(): Promise<CheckoutCompletePage> {
    await this.testId('finish').click();
    const complete = new CheckoutCompletePage(this.page);
    await complete.expectLoaded();
    return complete;
  }
}
