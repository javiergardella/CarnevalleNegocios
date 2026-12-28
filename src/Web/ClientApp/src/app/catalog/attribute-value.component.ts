import { Component, Input } from '@angular/core';
import { ListingAttributeValue } from './catalog.models';

const NUMBER_FORMAT = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 2 });

@Component({
  standalone: false,
  selector: 'app-attribute-value',
  template: `
    @if (attribute.type === 'boolean') {
      <span>{{ (attribute.value === 'true' ? 'common.yes' : 'common.no') | translate }}</span>
    } @else {
      <span>{{ text }}</span>
    }
  `
})
export class AttributeValueComponent {
  @Input({ required: true }) attribute: ListingAttributeValue;

  get text(): string {
    const { type, unit, value } = this.attribute;
    if (type === 'number' && unit && !Number.isNaN(Number(value))) {
      return `${NUMBER_FORMAT.format(Number(value))} ${unit}`;
    }
    return unit ? `${value} ${unit}` : value;
  }
}
