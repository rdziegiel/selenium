export interface CheckoutInfo {
  firstName: string;
  lastName: string;
  postalCode: string;
}

export const validCheckoutInfo: CheckoutInfo = {
  firstName: 'Jan',
  lastName: 'Kowalski',
  postalCode: '30-001',
};
