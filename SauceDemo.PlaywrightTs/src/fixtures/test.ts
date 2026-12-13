import { test as base, expect } from '@playwright/test';
import { InventoryPage } from '../pages/InventoryPage';
import { LoginPage } from '../pages/LoginPage';

type Pages = {
  loginPage: LoginPage;
  inventoryPage: InventoryPage;
};

type Hooks = {
  /** Automatyczny „BaseTest”: kod przed i po każdym teście (jak [SetUp] / [TearDown] w NUnit). */
  testHooks: void;
};

/**
 * Własny `test` z gotowymi Page Objectami jako fixture'ami.
 * Każdy test dostaje świeży kontekst przeglądarki (izolacja jak w wersji C#).
 *
 * Odpowiedniki NUnit:
 *   [OneTimeSetUp] (GlobalSetup)  -> tests/auth.setup.ts (projekt "setup")
 *   [SetUp] / [TearDown] w bazie  -> fixture `testHooks` poniżej (auto: true, działa w każdym teście)
 *   [SetUp] / [TearDown] w klasie -> test.beforeEach / test.afterEach w test.describe w pliku *.spec.ts
 */
export const test = base.extend<Pages & Hooks>({
  testHooks: [
    async ({ page }, use, testInfo) => {
      // ===== BEFORE TEST (odpowiednik [SetUp]) =====
      console.log(`▶ START: ${testInfo.titlePath.slice(1).join(' › ')}`);

      await use(); // <- tutaj wykonuje się test

      // ===== AFTER TEST (odpowiednik [TearDown]) =====
      // Strona jest jeszcze otwarta - kontekst zamyka się dopiero po tym bloku.
      const failed = testInfo.status !== testInfo.expectedStatus;
      if (failed) {
        // Jak w C#: zrzut całej strony (FullPage) + adres, na którym test się wywrócił.
        // Zwykły zrzut ekranu i trace dodaje już config (screenshot / trace w playwright.config.ts).
        try {
          await testInfo.attach('full-page screenshot', {
            body: await page.screenshot({ fullPage: true }),
            contentType: 'image/png',
          });
          await testInfo.attach('page url', { body: page.url(), contentType: 'text/plain' });
        } catch (error) {
          console.log(`Could not capture artifacts: ${(error as Error).message}`);
        }
      }
      console.log(`■ END:   ${testInfo.title} -> ${testInfo.status} (${testInfo.duration} ms)`);
    },
    { auto: true },
  ],

  loginPage: async ({ page }, use) => {
    await use(new LoginPage(page));
  },
  inventoryPage: async ({ page }, use) => {
    await use(new InventoryPage(page));
  },
});

export { expect };
