import type { Locator, Page } from '@playwright/test';
import { SideMenuComponent } from './SideMenuComponent';
import { CartPage } from '../pages/CartPage';
import type { LoginPage } from '../pages/LoginPage';

/** Element wspólny dla stron po zalogowaniu: nagłówek z koszykiem i menu. */
export class HeaderComponent {
  readonly cartLink: Locator;
  readonly cartBadge: Locator;
  readonly menu: SideMenuComponent;

  constructor(private readonly page: Page) {
    this.cartLink = page.getByTestId('shopping-cart-link');
    this.cartBadge = page.getByTestId('shopping-cart-badge');
    this.menu = new SideMenuComponent(page);
  }

  async openCart(): Promise<CartPage> {
    await this.cartLink.click();
    const cart = new CartPage(this.page);
    await cart.expectLoaded();
    return cart;
  }

  async logout(): Promise<LoginPage> {
    return this.menu.logout();
  }
}
