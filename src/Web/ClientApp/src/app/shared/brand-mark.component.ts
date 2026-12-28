import { Component, Input } from '@angular/core';

@Component({
  standalone: false,
  selector: 'app-brand-mark',
  template: `
    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 48" [attr.width]="size" [attr.height]="size" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
      <path d="M9 11V37H15A13 13 0 0 0 15 11Z" stroke-width="3.6" />
      <path d="M40.2 14.8A13 13 0 1 0 40.2 33.2" stroke-width="3.6" />
    </svg>
  `
})
export class BrandMarkComponent {
  @Input() size = 32;
}
