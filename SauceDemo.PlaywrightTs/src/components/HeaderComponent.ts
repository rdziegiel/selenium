import type { Locator, Page } from '@playwright/test';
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

  async logout(): Promise<LoginPage> {
    await this.page.locator('#react-burger-menu-btn').click();
    await this.page.getByTestId('logout-sidebar-link').click();
    const login = new LoginPage(this.page);
    await login.expectLoaded();
    return login;
  }
}
