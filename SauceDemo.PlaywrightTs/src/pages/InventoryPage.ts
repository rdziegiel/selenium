import { BasePage } from './BasePage';
import { HeaderComponent } from '../components/HeaderComponent';
import { toPrice, toSlug } from '../helpers/strings';
import type { Product } from '../models/product';
import type { SortOption } from '../models/sortOption';

export class InventoryPage extends BasePage {
  readonly relativeUrl = '/inventory.html';

  readonly header = new HeaderComponent(this.page);
  readonly title = this.testId('title');
  readonly items = this.testId('inventory-item');
  readonly itemNames = this.testId('inventory-item-name');
  readonly itemPrices = this.testId('inventory-item-price');
  private readonly sortDropdown = this.testId('product-sort-container');

  async addToCart(productName: string): Promise<void> {
    await this.testId(`add-to-cart-${toSlug(productName)}`).click();
  }

  async removeFromCart(productName: string): Promise<void> {
    await this.testId(`remove-${toSlug(productName)}`).click();
  }

  async sortBy(option: SortOption): Promise<void> {
    await this.sortDropdown.selectOption(option);
  }

  async getProducts(): Promise<Product[]> {
    await this.items.first().waitFor();
    const names = await this.itemNames.allInnerTexts();
    const prices = await this.itemPrices.allInnerTexts();
    return names.map((name, i) => ({ name, price: toPrice(prices[i]) }));
  }
}
