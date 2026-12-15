import type { Locator } from '@playwright/test';
import { BasePage } from './BasePage';
import { ProductDetailsPage } from './ProductDetailsPage';
import { FooterComponent } from '../components/FooterComponent';
import { HeaderComponent } from '../components/HeaderComponent';
import { toPrice, toSlug } from '../helpers/strings';
import type { Product } from '../models/product';
import type { SortOption } from '../models/sortOption';

export class InventoryPage extends BasePage {
  readonly relativeUrl = '/inventory.html';

  readonly header = new HeaderComponent(this.page);
  readonly footer = new FooterComponent(this.page);
  readonly title = this.testId('title');
  readonly items = this.testId('inventory-item');
  readonly itemNames = this.testId('inventory-item-name');
  readonly itemPrices = this.testId('inventory-item-price');
  private readonly sortDropdown = this.testId('product-sort-container');

  item(productName: string): Locator {
    return this.items.filter({ has: this.page.getByText(productName, { exact: true }) });
  }

  addToCartButton(productName: string): Locator {
    return this.testId(`add-to-cart-${toSlug(productName)}`);
  }

  removeButton(productName: string): Locator {
    return this.testId(`remove-${toSlug(productName)}`);
  }

  /** Klika nazwę produktu i zwraca stronę jego szczegółów. */
  async openProduct(productName: string): Promise<ProductDetailsPage> {
    await this.itemNames.getByText(productName, { exact: true }).click();
    const details = new ProductDetailsPage(this.page);
    await details.expectLoaded();
    return details;
  }

  /** Klika obrazek produktu (drugi link do szczegółów, obok nazwy). */
  async openProductByImage(productName: string): Promise<ProductDetailsPage> {
    await this.item(productName).locator("[data-test$='-img-link']").click();
    const details = new ProductDetailsPage(this.page);
    await details.expectLoaded();
    return details;
  }

  async addToCart(productName: string): Promise<void> {
    await this.addToCartButton(productName).click();
  }

  async removeFromCart(productName: string): Promise<void> {
    await this.removeButton(productName).click();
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
