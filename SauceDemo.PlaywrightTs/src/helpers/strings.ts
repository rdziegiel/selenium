/** "Sauce Labs Backpack" -> "sauce-labs-backpack" (tak buduje się data-test przycisków). */
export function toSlug(value: string): string {
  return value.trim().toLowerCase().replaceAll(' ', '-');
}

/** "$29.99" -> 29.99 */
export function toPrice(text: string): number {
  return Number.parseFloat(text.replace('$', '').trim());
}

/** 29.99 -> "$29.99" */
export function toPriceText(price: number): string {
  return `$${price.toFixed(2)}`;
}
