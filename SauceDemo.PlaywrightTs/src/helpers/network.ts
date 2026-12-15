import type { BrowserContext } from '@playwright/test';

/**
 * Podstawia atrapę strony pod zewnętrzne adresy (np. saucelabs.com, x.com), żeby testy linków
 * sprawdzały działanie przycisku, a nie dostępność cudzego serwisu.
 */
export async function stubExternalSite(context: BrowserContext, url: RegExp): Promise<void> {
  await context.route(url, (route) =>
    route.fulfill({
      status: 200,
      contentType: 'text/html',
      body: '<html><body>external site stub</body></html>',
    }),
  );
}
