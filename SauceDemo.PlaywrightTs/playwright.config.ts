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

/** Literówka ma przerwać uruchomienie: pominięta po cichu dałaby zielony wynik bez testów. */
function parseBrowsers(value: string): BrowserName[] {
  const names = value.split(',').map((name) => name.trim()).filter(Boolean);
  const isKnown = (name: string): name is BrowserName => Object.hasOwn(browsers, name);
  const unknown = names.filter((name) => !isKnown(name));
  if (unknown.length > 0 || names.length === 0) {
    const reason = unknown.length > 0 ? `nieznana przeglądarka: ${unknown.join(', ')}` : 'pusta lista';
    throw new Error(`BROWSERS="${value}": ${reason}. Dozwolone: ${Object.keys(browsers).join(', ')}.`);
  }
  return [...new Set(names.filter(isKnown))];
}

const selectedBrowsers = parseBrowsers(process.env.BROWSERS ?? 'chromium');

export default defineConfig({
  testDir: './tests',
  outputDir: 'test-results',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  workers: process.env.CI ? 2 : 4,
  timeout: 30_000,
  expect: { timeout: 5_000 },
  reporter: [
    ['list'],
    ['html', { open: 'never' }],
    // Wejście dla scripts/test-summary.js (podsumowanie przebiegu w CI).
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
