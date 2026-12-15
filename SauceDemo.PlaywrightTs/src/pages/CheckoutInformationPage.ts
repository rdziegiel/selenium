import { BasePage } from './BasePage';
import { CartPage } from './CartPage';
import { CheckoutOverviewPage } from './CheckoutOverviewPage';
import type { CheckoutInfo } from '../models/checkoutInfo';

export class CheckoutInformationPage extends BasePage {
  readonly relativeUrl = '/checkout-step-one.html';

  readonly errorMessage = this.testId('error');
  readonly errorCloseButton = this.testId('error-button');

  /** Zamyka komunikat błędu przyciskiem X. */
  async closeError(): Promise<void> {
    await this.errorCloseButton.click();
  }

  /** "Cancel" na formularzu wraca do koszyka. */
  async cancel(): Promise<CartPage> {
    await this.testId('cancel').click();
    const cart = new CartPage(this.page);
    await cart.expectLoaded();
    return cart;
  }

  async fill(info: CheckoutInfo): Promise<void> {
    await this.testId('firstName').fill(info.firstName);
    await this.testId('lastName').fill(info.lastName);
    await this.testId('postalCode').fill(info.postalCode);
  }

  /** Klika "Continue" bez oczekiwania na przejście (np. gdy testujemy walidację). */
  async submit(): Promise<void> {
    await this.testId('continue').click();
  }

  async continueWith(info: CheckoutInfo): Promise<CheckoutOverviewPage> {
    await this.fill(info);
    await this.submit();
    const overview = new CheckoutOverviewPage(this.page);
    await overview.expectLoaded();
    return overview;
  }
}
