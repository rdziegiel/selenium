import { expect, type Locator, type Page } from '@playwright/test';
import type { BasePage } from '../pages/BasePage';
import { DynamicCatalogLazyLoadPage } from '../pages/DynamicCatalogLazyLoadPage';
import { DynamicCatalogSliderPage } from '../pages/DynamicCatalogSliderPage';
import { DynamicCatalogSpinnerPage } from '../pages/DynamicCatalogSpinnerPage';
import { InventoryPage } from '../pages/InventoryPage';
import { LoginPage } from '../pages/LoginPage';

/**
 * Menu boczne (przycisk z trzema kreskami), dostępne na każdej stronie po zalogowaniu.
 * Akcje same otwierają menu, jeśli jest zamknięte.
 */
export class SideMenuComponent {
  readonly openButton: Locator;
  readonly closeButton: Locator;

  readonly allItemsLink: Locator;
  readonly dynamicCatalogLink: Locator;
  readonly dynamicCatalogSubmenu: Locator;
  readonly lazyLoadLink: Locator;
  readonly spinnerLink: Locator;
  readonly sliderLink: Locator;
  readonly aboutLink: Locator;
  readonly logoutLink: Locator;
  readonly resetAppStateLink: Locator;

  /**
   * Panel menu (react-burger-menu). Stan otwarcia mówi atrybut aria-hidden panelu.
   * Zamknięte menu najpierw jest tylko wysunięte poza ekran (Playwright uznaje jego linki za widoczne),
   * a atrybut hidden (display: none) dostaje dopiero ok. 0,5 s później, po zakończeniu animacji.
   */
  readonly panel: Locator;

  constructor(private readonly page: Page) {
    this.openButton = page.locator('#react-burger-menu-btn');
    this.closeButton = page.locator('#react-burger-cross-btn');
    this.allItemsLink = page.getByTestId('inventory-sidebar-link');
    this.dynamicCatalogLink = page.getByTestId('dynamic-catalog-sidebar-link');
    this.dynamicCatalogSubmenu = page.getByTestId('dynamic-catalog-submenu');
    this.lazyLoadLink = page.getByTestId('dynamic-catalog-lazy-load-link');
    this.spinnerLink = page.getByTestId('dynamic-catalog-spinner-link');
    this.sliderLink = page.getByTestId('dynamic-catalog-slider-link');
    this.aboutLink = page.getByTestId('about-sidebar-link');
    this.logoutLink = page.getByTestId('logout-sidebar-link');
    this.resetAppStateLink = page.getByTestId('reset-sidebar-link');
    this.panel = page.locator('.bm-menu-wrap');
  }

  async isOpen(): Promise<boolean> {
    return (await this.panel.getAttribute('aria-hidden')) === 'false';
  }

  /**
   * Otwiera menu. Najpierw czeka, aż zamknięte menu się ustabilizuje (atrybut hidden): kliknięcie
   * w ciągu ok. 0,5 s od wyrenderowania strony albo od zamknięcia menu otwiera je tylko pozornie —
   * spóźnione hidden="true" ukrywa panel mimo aria-hidden="false" i linki pozostają niewidoczne
   * (błąd komponentu menu w aplikacji, widoczny na wolniejszych maszynach CI).
   */
  async open(): Promise<void> {
    await expect(this.panel).toBeHidden();
    await this.openButton.click();
    await expect(this.panel).toHaveAttribute('aria-hidden', 'false');
    await expect(this.panel).toBeVisible();
  }

  /** Zamyka menu przyciskiem X i czeka do końca animacji (panel ukryty). */
  async close(): Promise<void> {
    await this.closeButton.click();
    await expect(this.panel).toHaveAttribute('aria-hidden', 'true');
    await expect(this.panel).toBeHidden();
  }

  async goToAllItems(): Promise<InventoryPage> {
    await this.clickInMenu(this.allItemsLink);
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }

  /** Rozwija lub zwija podmenu Dynamic Catalog. */
  async toggleDynamicCatalog(): Promise<void> {
    await this.clickInMenu(this.dynamicCatalogLink);
  }

  async openLazyLoadCatalog(): Promise<DynamicCatalogLazyLoadPage> {
    return this.openDynamicCatalog(this.lazyLoadLink, new DynamicCatalogLazyLoadPage(this.page));
  }

  async openSpinnerCatalog(): Promise<DynamicCatalogSpinnerPage> {
    return this.openDynamicCatalog(this.spinnerLink, new DynamicCatalogSpinnerPage(this.page));
  }

  async openSliderCatalog(): Promise<DynamicCatalogSliderPage> {
    return this.openDynamicCatalog(this.sliderLink, new DynamicCatalogSliderPage(this.page));
  }

  /** Klika "About" (zewnętrzna strona saucelabs.com, w tej samej karcie). */
  async clickAbout(): Promise<void> {
    await this.clickInMenu(this.aboutLink);
  }

  async logout(): Promise<LoginPage> {
    await this.clickInMenu(this.logoutLink);
    const login = new LoginPage(this.page);
    await login.expectLoaded();
    return login;
  }

  async resetAppState(): Promise<void> {
    await this.clickInMenu(this.resetAppStateLink);
  }

  private async openDynamicCatalog<T extends BasePage>(link: Locator, target: T): Promise<T> {
    if (!(await this.isOpen()) || (await this.dynamicCatalogLink.getAttribute('aria-expanded')) !== 'true') {
      await this.toggleDynamicCatalog();
      await expect(this.dynamicCatalogLink).toHaveAttribute('aria-expanded', 'true');
    }

    await link.click();
    await target.expectLoaded();
    return target;
  }

  private async clickInMenu(link: Locator): Promise<void> {
    if (!(await this.isOpen())) {
      await this.open();
    }
    await link.click();
  }
}
