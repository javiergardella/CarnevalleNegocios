import { Component } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { BRANDING, whatsappUrl } from '../branding';

@Component({
  standalone: false,
  selector: 'app-contact',
  templateUrl: './contact.component.html'
})
export class ContactComponent {
  readonly branding = BRANDING;

  constructor(private translate: TranslateService) {}

  get whatsappLink(): string {
    return whatsappUrl(this.translate.instant('public.whatsappGreeting'));
  }

  get phoneLink(): string {
    return 'tel:' + this.branding.contact.phone.replace(/[^+\d]/g, '');
  }
}
