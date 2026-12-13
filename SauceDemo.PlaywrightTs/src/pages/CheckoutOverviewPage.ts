import { BasePage } from './BasePage';
import { CheckoutCompletePage } from './CheckoutCompletePage';

export class CheckoutOverviewPage extends BasePage {
  readonly relativeUrl = '/checkout-step-two.html';

  readonly itemNames = this.testId('inventory-item-name');
  readonly subtotal = this.testId('subtotal-label');
  readonly tax = this.testId('tax-label');
  readonly total = this.testId('total-label');

  async finish(): Promise<CheckoutCompletePage> {
    await this.testId('finish').click();
    const complete = new CheckoutCompletePage(this.page);
    await complete.expectLoaded();
    return complete;
  }
}
