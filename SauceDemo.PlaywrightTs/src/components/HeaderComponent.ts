import { expect, type Locator, type Page } from '@playwright/test';
import { CartPage } from '../pages/CartPage';
import { LoginPage } from '../pages/LoginPage';

/** Element wspólny dla stron po zalogowaniu: nagłówek z koszykiem i menu. */
export class HeaderComponent {
  constructor(private readonly page: Page) {}

  get cartLink(): Locator {
    return this.page.getByTestId('shopping-cart-link');
  }

  get cartBadge(): Locator {
    return this.page.getByTestId('shopping-cart-badge');
  }

  async openCart(): Promise<CartPage> {
    await this.cartLink.click();
    const cart = new CartPage(this.page);
    await cart.expectLoaded();
    return cart;
  }

  get menuButton(): Locator {
    return this.page.locator('#react-burger-menu-btn');
  }

  /**
   * Panel menu bocznego (react-burger-menu). Stan otwarcia mówi aria-hidden; zamknięte menu
   * dostaje atrybut hidden (display: none) dopiero ok. 0,5 s po wyrenderowaniu strony lub zamknięciu.
   */
  get menuPanel(): Locator {
    return this.page.locator('.bm-menu-wrap');
  }

  /**
   * Otwiera menu boczne. Najpierw czeka, aż zamknięte menu się ustabilizuje (panel ukryty):
   * kliknięcie w ciągu ok. 0,5 s od wyrenderowania strony otwiera je tylko pozornie —
   * spóźnione hidden="true" ukrywa panel mimo aria-hidden="false" i linki są niewidoczne
   * (błąd komponentu menu w aplikacji, widoczny na wolniejszych maszynach CI).
   */
  async openMenu(): Promise<void> {
    await expect(this.menuPanel).toBeHidden();
    await this.menuButton.click();
    await expect(this.menuPanel).toHaveAttribute('aria-hidden', 'false');
    await expect(this.menuPanel).toBeVisible();
  }

  async logout(): Promise<LoginPage> {
    await this.openMenu();
    await this.page.getByTestId('logout-sidebar-link').click();
    const login = new LoginPage(this.page);
    await login.expectLoaded();
    return login;
  }
}
