import { Component, Input, OnChanges, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { CatalogService } from './catalog.service';
import { FormErrorsService } from '../shared/forms/form-errors.service';
import { ToastService } from '../shared/toast/toast.service';

@Component({
  standalone: false,
  selector: 'app-inquiry-form',
  templateUrl: './inquiry-form.component.html'
})
export class InquiryFormComponent implements OnChanges {
  @Input() listingId: number | null = null;
  @Input() defaultMessage = '';

  form = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    phone: ['', [Validators.maxLength(40)]],
    email: ['', [Validators.email, Validators.maxLength(256)]],
    message: ['', [Validators.required, Validators.maxLength(2000)]]
  });
  generalErrors = signal<string[]>([]);
  sending = signal(false);

  constructor(
    private fb: FormBuilder,
    private catalog: CatalogService,
    private formErrors: FormErrorsService,
    private toasts: ToastService,
    private translate: TranslateService
  ) {}

  ngOnChanges(): void {
    if (!this.form.controls.message.dirty) {
      this.form.controls.message.setValue(this.defaultMessage);
    }
  }

  send(): void {
    this.form.markAllAsTouched();
    this.generalErrors.set([]);
    if (this.form.invalid) {
      return;
    }
    const value = this.form.getRawValue();
    if (!value.phone.trim() && !value.email.trim()) {
      this.generalErrors.set([this.translate.instant('inquiry.contactRequired')]);
      return;
    }
    this.sending.set(true);
    this.catalog.createInquiry({ listingId: this.listingId, name: value.name, phone: value.phone, email: value.email, message: value.message }).subscribe({
      next: () => {
        this.sending.set(false);
        this.form.reset({ name: '', phone: '', email: '', message: this.defaultMessage });
        this.toasts.show(this.translate.instant('inquiry.sent'), 'success');
      },
      error: error => {
        this.sending.set(false);
        this.generalErrors.set(this.formErrors.apply(error, this.form).general);
      }
    });
  }
}
