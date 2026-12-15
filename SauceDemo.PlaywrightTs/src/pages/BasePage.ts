import { expect, type Locator, type Page } from '@playwright/test';

/**
 * Bazowa klasa Page Object. Strony wystawiają lokatory i akcje,
 * a asercje biznesowe zostają w testach.
 */
export abstract class BasePage {
  /** Adres względny względem baseURL. */
  abstract readonly relativeUrl: string;

  constructor(protected readonly page: Page) {}

  async open(): Promise<void> {
    await this.page.goto(this.relativeUrl);
    await this.expectLoaded();
  }

  /**
   * Synchronizacja: czeka (z retry), aż przeglądarka znajdzie się pod adresem tej strony.
   * Dopuszcza parametry zapytania (np. /inventory-item.html?id=4).
   */
  async expectLoaded(): Promise<void> {
    const escaped = this.relativeUrl.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
    await expect(this.page).toHaveURL(new RegExp(`${escaped}(\\?.*)?$`));
  }

  /** Aplikacja oznacza elementy atrybutem data-test (skonfigurowane jako testIdAttribute). */
  protected testId(id: string): Locator {
    return this.page.getByTestId(id);
  }
}
