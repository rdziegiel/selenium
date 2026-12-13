import { defineConfig, devices } from '@playwright/test';
import { standardUserState } from './src/config/paths';

/**
 * Ustawienia przez zmienne środowiskowe (odpowiednik appsettings.json + TEST_* z wersji C#):
 *   BASE_URL   adres aplikacji (domyślnie https://www.saucedemo.com)
 *   BROWSERS   lista przeglądarek: chromium,firefox,webkit (domyślnie chromium)
 *   SLOW_MO    spowolnienie akcji w ms (przydatne razem z --headed)
 */
const browsers = {
  chromium: devices['Desktop Chrome'],
  firefox: devices['Desktop Firefox'],
  webkit: devices['Desktop Safari'],
} as const;
type BrowserName = keyof typeof browsers;

const selectedBrowsers = (process.env.BROWSERS ?? 'chromium')
  .split(',')
  .map((name) => name.trim())
  .filter((name): name is BrowserName => name in browsers);

export default defineConfig({
  testDir: './tests',
  outputDir: 'test-results',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  workers: process.env.CI ? 2 : 4,
  timeout: 30_000,
  expect: { timeout: 5_000 },
  // W CI dodatkowo wyniki w JSON: z nich workflow nocny bierze liczby testów do maila.
  reporter: [
    ['list'],
    ['html', { open: 'never' }],
    ...(process.env.CI ? [['json', { outputFile: 'test-results/results.json' }] as const] : []),
  ],

  use: {
    baseURL: process.env.BASE_URL ?? 'https://www.saucedemo.com',
    testIdAttribute: 'data-test', // aplikacja oznacza elementy atrybutem data-test
    locale: 'en-US',
    actionTimeout: 10_000,
    navigationTimeout: 30_000,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    launchOptions: { slowMo: Number(process.env.SLOW_MO ?? 0) },
    // Lokalnie widoczne okno, w CI (CI=true, np. GitHub Actions) bez okien.
    headless: !!process.env.CI,
  },

  projects: [
    // Jednorazowe logowanie: zapisuje sesję do .auth/standard_user.json
    {
      name: 'setup',
      testMatch: /auth\.setup\.ts/,
      use: { ...devices['Desktop Chrome'] },
    },
    // Właściwe testy, uruchamiane z zapisaną sesją (login.spec.ts jej nie używa)
    ...selectedBrowsers.map((name) => ({
      name,
      testMatch: /.*\.spec\.ts/,
      dependencies: ['setup'],
      use: { ...browsers[name], storageState: standardUserState },
    })),
  ],
});
