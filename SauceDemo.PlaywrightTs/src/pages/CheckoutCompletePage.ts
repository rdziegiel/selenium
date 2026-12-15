import type { Download } from '@playwright/test';
import { BasePage } from './BasePage';
import { InventoryPage } from './InventoryPage';

export class CheckoutCompletePage extends BasePage {
  readonly relativeUrl = '/checkout-complete.html';

  readonly header = this.testId('complete-header');
  readonly generatePdfOrderButton = this.testId('generate-pdf-order');

  /** Klika "Generate PDF order" i zwraca pobrany plik. */
  async generatePdfOrder(): Promise<Download> {
    const [download] = await Promise.all([
      this.page.waitForEvent('download'),
      this.generatePdfOrderButton.click(),
    ]);
    return download;
  }

  async backToProducts(): Promise<InventoryPage> {
    await this.testId('back-to-products').click();
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }
}
