import { Component, ElementRef, OnInit, ViewChild, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { Inquiry, InquiryStatus } from '../../catalog/catalog.models';
import { CatalogService } from '../../catalog/catalog.service';
import { DataTableAction, DataTableActionEvent, DataTableColumn } from '../../shared/data-table/data-table.component';
import { FormErrorsService } from '../../shared/forms/form-errors.service';
import { ToastService } from '../../shared/toast/toast.service';

const DATE_FORMAT = new Intl.DateTimeFormat('es-AR', { dateStyle: 'short', timeStyle: 'short' });

@Component({
  standalone: false,
  selector: 'app-admin-inquiries',
  templateUrl: './admin-inquiries.component.html'
})
export class AdminInquiriesComponent implements OnInit {
  @ViewChild('viewDialog') viewDialogRef: ElementRef<HTMLDialogElement>;

  inquiries = signal<Inquiry[] | null>(null);
  selected = signal<Inquiry | null>(null);

  columns: DataTableColumn[] = [
    { data: 'createdAt', title: 'adminInquiries.date', render: (value: string, type) => type === 'display' ? DATE_FORMAT.format(new Date(value)) : value },
    { data: 'name', title: 'inquiry.name' },
    { data: 'phone', title: 'inquiry.phone' },
    { data: 'email', title: 'inquiry.email' },
    { data: 'listingTitle', title: 'adminInquiries.listing', render: (value: string | null) => this.escape(value ?? this.translate.instant('adminInquiries.general')) },
    { data: 'status', title: 'adminInquiries.status', render: (value: InquiryStatus) => this.escape(this.translate.instant('adminInquiries.statuses.' + value)) }
  ];
  actions: DataTableAction[] = [
    { name: 'view', label: 'adminInquiries.view', icon: 'eye' },
    { name: 'handle', label: 'adminInquiries.markHandled', icon: 'circle-check', visible: (row: Inquiry) => row.status === 'new' },
    { name: 'delete', label: 'common.delete', icon: 'trash' }
  ];
  tableOptions = { order: [[0, 'desc']] };

  constructor(
    private catalog: CatalogService,
    private formErrors: FormErrorsService,
    private translate: TranslateService,
    private toasts: ToastService
  ) {}

  ngOnInit(): void {
    this.catalog.getInquiries().subscribe({
      next: inquiries => this.inquiries.set(inquiries),
      error: error => console.error(error)
    });
  }

  onAction(event: DataTableActionEvent): void {
    const inquiry = event.row as Inquiry;
    if (event.action === 'view') {
      this.selected.set(inquiry);
      this.viewDialogRef.nativeElement.showModal();
    } else if (event.action === 'handle') {
      this.setStatus(inquiry, 'handled');
    } else if (event.action === 'delete' && confirm(this.translate.instant('common.deleteConfirm', { name: inquiry.name }))) {
      this.delete(inquiry);
    }
  }

  closeDialog(): void {
    this.viewDialogRef.nativeElement.close();
    this.selected.set(null);
  }

  toggleSelected(): void {
    const inquiry = this.selected()!;
    this.setStatus(inquiry, inquiry.status === 'new' ? 'handled' : 'new');
  }

  formatDate(value: string): string {
    return DATE_FORMAT.format(new Date(value));
  }

  phoneLink(phone: string): string {
    return 'tel:' + phone.replace(/[^+\d]/g, '');
  }

  whatsappLink(phone: string): string {
    return 'https://wa.me/' + phone.replace(/\D/g, '');
  }

  private setStatus(inquiry: Inquiry, status: InquiryStatus): void {
    this.catalog.setInquiryStatus(inquiry.id, status).subscribe({
      next: updated => {
        this.inquiries.update(items => items!.map(i => i.id === updated.id ? { ...updated } : i));
        if (this.selected()?.id === updated.id) {
          this.selected.set({ ...updated });
        }
      },
      error: error => this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminInquiries.updateError')), 'danger')
    });
  }

  private delete(inquiry: Inquiry): void {
    this.catalog.deleteInquiry(inquiry.id).subscribe({
      next: () => this.inquiries.update(items => items!.filter(i => i.id !== inquiry.id)),
      error: error => this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminInquiries.updateError')), 'danger')
    });
  }

  private escape(value: unknown): string {
    return String(value ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  }
}
