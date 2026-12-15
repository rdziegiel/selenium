import { test } from '@playwright/test';

/**
 * Pomija test opisujący znany błąd aplikacji do podanej daty (odpowiednik [Ignore(..., Until = "...")] w C#).
 * Od tej daty test uruchomi się znowu i pokaże, czy błąd naprawiono. Wywołaj na początku testu.
 */
export function skipKnownBug(until: string, reason: string): void {
  test.skip(Date.now() < Date.parse(until), `Błąd aplikacji: ${reason}`);
}
