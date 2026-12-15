import type { Locator } from '@playwright/test';
import { BasePage } from './BasePage';

/**
 * Dynamic Catalog → Slider: karuzela z jednym produktem naraz. Przewija się sama (co ok. 2 s),
 * a kropki pod spodem pozwalają wybrać produkt.
 */
export class DynamicCatalogSliderPage extends BasePage {
  readonly relativeUrl = '/dynamic-catalog-slider.html';

  readonly currentProductName = this.testId('dynamic-catalog-slider-item-name');
  readonly dots = this.page.locator("[data-test^='dynamic-catalog-slider-dot-']");
  readonly activeDot = this.page.locator("[data-test^='dynamic-catalog-slider-dot-'][aria-current='true']");

  dot(index: number): Locator {
    return this.testId(`dynamic-catalog-slider-dot-${index}`);
  }

  /** Indeks aktualnie wyświetlanego produktu (z atrybutu data-test aktywnej kropki). */
  async getActiveIndex(): Promise<number> {
    const value = await this.activeDot.getAttribute('data-test');
    const index = /-(\d+)$/.exec(value ?? '')?.[1];
    if (index === undefined) throw new Error(`Unexpected data-test of the active dot: ${value}`);
    return Number(index);
  }

  /** Nazwa produktu, którą pokazuje kropka (aria-label: "Show <nazwa>"). */
  async getDotProductName(index: number): Promise<string> {
    const label = await this.dot(index).getAttribute('aria-label');
    if (!label) throw new Error(`Slider dot ${index} has no aria-label`);
    return label.replace('Show ', '');
  }

  /**
   * Zatrzymuje samoczynne przewijanie (zegar strony). Karuzela przewija się co 2 s niezależnie od kliknięć,
   * więc bez tego wybrany produkt może zniknąć po ułamku sekundy, zanim asercja go zobaczy.
   * Wymaga page.clock.install() przed otwarciem karuzeli.
   */
  async pauseAutoplay(): Promise<void> {
    const now = await this.page.evaluate(() => Date.now());
    await this.page.clock.pauseAt(now + 1_000);
  }

  async showProduct(index: number): Promise<void> {
    await this.dot(index).click();
  }
}
