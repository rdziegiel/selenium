import { test, expect } from '../src/fixtures/test';
import { stubExternalSite } from '../src/helpers/network';

// Linki w stopce. Zewnętrzne serwisy są podmienione atrapą (stubExternalSite).
test.describe('Footer', { tag: '@buttons' }, () => {
  test.beforeEach(async ({ inventoryPage }) => {
    await inventoryPage.open();
  });

  const socialLinks = [
    { testId: 'social-x', url: 'https://x.com/saucelabs' },
    { testId: 'social-facebook', url: 'https://www.facebook.com/saucelabs' },
    { testId: 'social-linkedin', url: 'https://www.linkedin.com/company/sauce-labs/' },
  ];

  for (const { testId, url } of socialLinks) {
    test(`social link opens profile in a new tab: ${testId}`, async ({ page, context, inventoryPage }) => {
      await stubExternalSite(context, /^https:\/\/(x\.com|www\.facebook\.com|www\.linkedin\.com)\//);
      const link = inventoryPage.footer.socialLink(testId);

      const [newTab] = await Promise.all([context.waitForEvent('page'), link.click()]);

      await expect(newTab).toHaveURL(url);
      await expect(page).toHaveURL(/\/inventory\.html$/); // aplikacja zostaje w pierwszej karcie
      await expect(link).toHaveAttribute('rel', /noreferrer/);
    });
  }
});
