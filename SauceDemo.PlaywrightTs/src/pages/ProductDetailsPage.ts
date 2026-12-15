import { BasePage } from './BasePage';
import { InventoryPage } from './InventoryPage';
import { HeaderComponent } from '../components/HeaderComponent';

/** Szczegóły pojedynczego produktu (/inventory-item.html?id=...). */
export class ProductDetailsPage extends BasePage {
  readonly relativeUrl = '/inventory-item.html';

  readonly header = new HeaderComponent(this.page);
  readonly name = this.testId('inventory-item-name');
  readonly description = this.testId('inventory-item-desc');
  readonly price = this.testId('inventory-item-price');
  readonly addToCartButton = this.testId('add-to-cart');
  readonly removeButton = this.testId('remove');

  async addToCart(): Promise<void> {
    await this.addToCartButton.click();
  }

  async removeFromCart(): Promise<void> {
    await this.removeButton.click();
  }

  async backToProducts(): Promise<InventoryPage> {
    await this.testId('back-to-products').click();
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }
}
