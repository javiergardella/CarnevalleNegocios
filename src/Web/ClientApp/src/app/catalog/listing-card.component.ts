import { Component, Input } from '@angular/core';
import { ListingSummary } from './catalog.models';

@Component({
  standalone: false,
  selector: 'app-listing-card',
  templateUrl: './listing-card.component.html'
})
export class ListingCardComponent {
  @Input({ required: true }) listing: ListingSummary;

  get link(): (string | number)[] {
    return ['/publicaciones', this.listing.id, this.listing.slug];
  }
}
