import { BasePage } from './BasePage';

/** Dynamic Catalog → Spinner: produkty pojawiają się po chwili ładowania. */
export class DynamicCatalogSpinnerPage extends BasePage {
  readonly relativeUrl = '/dynamic-catalog-spinner.html';

  readonly productNames = this.page.locator("[data-test^='spinner-item-'][data-test$='-name']");
}
