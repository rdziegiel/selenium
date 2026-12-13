/** Wartości są zarazem atrybutami value w kontrolce sortowania. */
export const SortOption = {
  NameAscending: 'az',
  NameDescending: 'za',
  PriceAscending: 'lohi',
  PriceDescending: 'hilo',
} as const;

export type SortOption = (typeof SortOption)[keyof typeof SortOption];
