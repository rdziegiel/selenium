export interface Product {
  name: string;
  price: number;
}

export const productNames = {
  backpack: 'Sauce Labs Backpack',
  bikeLight: 'Sauce Labs Bike Light',
  boltTShirt: 'Sauce Labs Bolt T-Shirt',
  fleeceJacket: 'Sauce Labs Fleece Jacket',
  onesie: 'Sauce Labs Onesie',
  redTShirt: 'Test.allTheThings() T-Shirt (Red)',
} as const;

/** Wszystkie produkty z listy (do testów sprawdzających każdy przycisk). */
export const allProductNames: string[] = Object.values(productNames);
