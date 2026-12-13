import { test as setup, expect } from '@playwright/test';
import { standardUserState } from '../src/config/paths';
import { users } from '../src/models/user';
import { LoginPage } from '../src/pages/LoginPage';

/**
 * Uruchamia się raz przed testami (projekt "setup").
 * Loguje się i zapisuje sesję, dzięki czemu testy "po zalogowaniu" nie powtarzają logowania.
 */
setup('log in once and save the session', async ({ page }) => {
  const loginPage = new LoginPage(page);
  await loginPage.open();
  const inventory = await loginPage.loginAs(users.standard);
  await expect(inventory.title).toHaveText('Products');

  await page.context().storageState({ path: standardUserState });
});
