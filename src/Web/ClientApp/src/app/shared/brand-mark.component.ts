import { Component, Input } from '@angular/core';

@Component({
  standalone: false,
  selector: 'app-brand-mark',
  template: `
    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 48" [attr.width]="size" [attr.height]="size" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
      <path d="M36.6 12.6A17 17 0 1 0 36.6 35.4" stroke-width="4.2" />
      <path d="M18.5 30.5V17.5L29.5 30.5V17.5" stroke-width="3.4" />
    </svg>
  `
})
export class BrandMarkComponent {
  @Input() size = 32;
}
