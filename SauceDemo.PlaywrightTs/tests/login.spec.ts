import { test, expect } from '../src/fixtures/test';
import { users } from '../src/models/user';

// Testy logowania startują jako niezalogowani (bez zapisanej sesji).
test.use({ storageState: { cookies: [], origins: [] } });

test.describe('Login', () => {
  test.beforeEach(async ({ loginPage }) => {
    await loginPage.open();
  });

  test('valid user can log in', { tag: '@smoke' }, async ({ loginPage }) => {
    const inventory = await loginPage.loginAs(users.standard);

    await expect(inventory.title).toHaveText('Products');
  });

  const invalidLogins = [
    { username: 'locked_out_user', password: 'secret_sauce', error: 'this user has been locked out' },
    { username: 'standard_user', password: 'wrong_password', error: 'do not match any user' },
    { username: '', password: 'secret_sauce', error: 'Username is required' },
    { username: 'standard_user', password: '', error: 'Password is required' },
  ];

  for (const { username, password, error } of invalidLogins) {
    test(`invalid login shows error: "${username}" / "${password}"`, async ({ loginPage }) => {
      await loginPage.login(username, password);

      await expect(loginPage.errorMessage).toContainText(error);
    });
  }

  test('error close button hides the error', { tag: '@buttons' }, async ({ loginPage }) => {
    await loginPage.login('', '');
    await expect(loginPage.errorMessage).toBeVisible();

    await loginPage.closeError();

    await expect(loginPage.errorMessage).toBeHidden();
  });

  test('logout returns to the login page', async ({ loginPage }) => {
    const inventory = await loginPage.loginAs(users.standard);

    const login = await inventory.header.logout();

    await expect(login.loginButton).toBeVisible();
  });

  test('inventory without login redirects to the login page', async ({ page, loginPage }) => {
    await page.goto('/inventory.html');

    await loginPage.expectLoaded();
    await expect(loginPage.errorMessage).toContainText('when you are logged in');
  });
});
