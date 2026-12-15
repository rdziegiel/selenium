import type { Locator } from '@playwright/test';
import { BasePage } from './BasePage';

/** Dynamic Catalog → Lazy Load: produkty doładowują się przy przewijaniu. */
export class DynamicCatalogLazyLoadPage extends BasePage {
  readonly relativeUrl = '/dynamic-catalog-lazy-load.html';

  /** Nazwy już załadowanych produktów (niezaładowane mają tylko placeholder). */
  readonly loadedProductNames = this.page.locator("[data-test^='lazy-load-item-'][data-test$='-name']");

  /** Pozycje jeszcze niezaładowane (szare placeholdery na końcu listy). */
  readonly placeholders = this.page.locator("[data-test^='lazy-load-item-'][data-test$='-placeholder']");

  productName(index: number): Locator {
    return this.testId(`lazy-load-item-${index}-name`);
  }

  /** Przewija do pierwszego placeholdera; jego pojawienie się na ekranie wyzwala doładowanie. */
  async scrollToPlaceholders(): Promise<void> {
    await this.placeholders.first().scrollIntoViewIfNeeded();
  }
}
