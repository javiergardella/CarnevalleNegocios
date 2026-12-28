import { Pipe, PipeTransform } from '@angular/core';
import { Currency } from './catalog.models';

const NUMBER_FORMAT = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 0 });

@Pipe({
  standalone: false,
  name: 'price'
})
export class PricePipe implements PipeTransform {
  transform(listing: { price: number | null, currency: Currency } | null | undefined): string | null {
    if (!listing || listing.price === null || listing.price === undefined) {
      return null;
    }
    return `${listing.currency === 'ARS' ? '$' : 'USD'} ${NUMBER_FORMAT.format(listing.price)}`;
  }
}
