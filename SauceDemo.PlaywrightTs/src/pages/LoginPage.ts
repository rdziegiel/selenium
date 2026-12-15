import { InventoryPage } from './InventoryPage';
import { BasePage } from './BasePage';
import type { User } from '../models/user';

export class LoginPage extends BasePage {
  readonly relativeUrl = '/';

  readonly usernameInput = this.testId('username');
  readonly passwordInput = this.testId('password');
  readonly loginButton = this.testId('login-button');
  readonly errorMessage = this.testId('error');
  readonly errorCloseButton = this.testId('error-button');

  /** Zamyka komunikat błędu przyciskiem X. */
  async closeError(): Promise<void> {
    await this.errorCloseButton.click();
  }

  async login(username: string, password: string): Promise<void> {
    await this.usernameInput.fill(username);
    await this.passwordInput.fill(password);
    await this.loginButton.click();
  }

  /** Loguje i zwraca stronę produktów (zakłada udane logowanie). */
  async loginAs(user: User): Promise<InventoryPage> {
    await this.login(user.username, user.password);
    const inventory = new InventoryPage(this.page);
    await inventory.expectLoaded();
    return inventory;
  }
}
