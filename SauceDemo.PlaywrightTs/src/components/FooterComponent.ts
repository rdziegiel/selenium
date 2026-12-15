import type { Locator, Page } from '@playwright/test';

/** Stopka z linkami do serwisów społecznościowych (otwierają się w nowej karcie). */
export class FooterComponent {
  constructor(private readonly page: Page) {}

  socialLink(testId: string): Locator {
    return this.page.getByTestId(testId);
  }
}
