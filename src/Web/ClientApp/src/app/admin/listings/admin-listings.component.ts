import { Component, ElementRef, OnInit, ViewChild, signal } from '@angular/core';
import { FormBuilder, FormControl, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import {
  AttributeDefinition, CURRENCIES, Category, Currency, LISTING_STATUSES, Listing, ListingPhoto, ListingStatus, ListingSummary,
  SaveListing
} from '../../catalog/catalog.models';
import { CatalogService } from '../../catalog/catalog.service';
import { PricePipe } from '../../catalog/price.pipe';
import { DataTableAction, DataTableActionEvent, DataTableColumn } from '../../shared/data-table/data-table.component';
import { FormErrorsService } from '../../shared/forms/form-errors.service';
import { ToastService } from '../../shared/toast/toast.service';

const DATE_FORMAT = new Intl.DateTimeFormat('es-AR');

@Component({
  standalone: false,
  selector: 'app-admin-listings',
  templateUrl: './admin-listings.component.html'
})
export class AdminListingsComponent implements OnInit {
  @ViewChild('editDialog') editDialogRef: ElementRef<HTMLDialogElement>;
  @ViewChild('deleteDialog') deleteDialogRef: ElementRef<HTMLDialogElement>;
  @ViewChild('fileInput') fileInputRef: ElementRef<HTMLInputElement>;

  readonly statuses = LISTING_STATUSES;
  readonly currencies = CURRENCIES;

  listings = signal<ListingSummary[] | null>(null);
  categories = signal<Category[]>([]);
  editorAttributes = signal<AttributeDefinition[]>([]);
  photos = signal<ListingPhoto[]>([]);
  uploading = signal(false);
  generalErrors = signal<string[]>([]);
  selected = signal<ListingSummary | null>(null);

  columns: DataTableColumn[] = [
    { data: 'title', title: 'adminListings.titleLabel' },
    { data: 'categoryName', title: 'catalog.category' },
    { data: 'price', title: 'catalog.price', className: 'dt-body-right', render: (value, type, row: ListingSummary) => type === 'display' ? this.escape(this.price.transform(row) ?? this.translate.instant('catalog.priceOnRequest')) : value ?? 0 },
    { data: 'status', title: 'adminListings.status', render: (value: ListingStatus) => this.escape(this.translate.instant('adminListings.statuses.' + value)) },
    { data: 'isFeatured', title: 'adminListings.featured', render: (value: boolean) => this.escape(this.translate.instant(value ? 'common.yes' : 'common.no')) },
    { data: 'createdAt', title: 'adminListings.createdAt', render: (value: string, type) => type === 'display' ? DATE_FORMAT.format(new Date(value)) : value }
  ];
  actions: DataTableAction[] = [
    { name: 'edit', label: 'common.edit', icon: 'pencil' },
    { name: 'view', label: 'adminListings.view', icon: 'eye', visible: (row: ListingSummary) => row.status === 'published' },
    { name: 'delete', label: 'common.delete', icon: 'trash' }
  ];
  tableOptions = { order: [[5, 'desc']] };

  form = this.fb.group({
    id: [0],
    title: ['', [Validators.required, Validators.maxLength(150)]],
    categoryId: [null as number | null, [Validators.required]],
    status: ['draft' as ListingStatus, [Validators.required]],
    isFeatured: [false],
    price: [null as number | null, [Validators.min(0)]],
    currency: ['USD' as Currency, [Validators.required]],
    priceNote: ['', [Validators.maxLength(60)]],
    location: ['', [Validators.required, Validators.maxLength(150)]],
    description: ['', [Validators.maxLength(4000)]],
    attributes: this.fb.record<string>({})
  });

  private readonly price = new PricePipe();

  constructor(
    private catalog: CatalogService,
    private fb: FormBuilder,
    private formErrors: FormErrorsService,
    private translate: TranslateService,
    private toasts: ToastService
  ) {}

  get isEditing(): boolean {
    return (this.form.value.id ?? 0) > 0;
  }

  ngOnInit(): void {
    this.catalog.getCategories().subscribe({
      next: categories => this.categories.set(categories),
      error: error => console.error(error)
    });
    this.load();
  }

  onAction(event: DataTableActionEvent): void {
    const listing = event.row as ListingSummary;
    if (event.action === 'edit') {
      this.showEditDialog(listing);
    } else if (event.action === 'view') {
      window.open(`/publicaciones/${listing.id}/${listing.slug}`, '_blank', 'noopener');
    } else if (event.action === 'delete') {
      this.selected.set(listing);
      this.deleteDialogRef.nativeElement.showModal();
    }
  }

  showNewDialog(): void {
    this.fill(null);
    this.editDialogRef.nativeElement.showModal();
    setTimeout(() => document.getElementById('title')?.focus(), 50);
  }

  showEditDialog(listing: ListingSummary): void {
    this.catalog.getManagedListing(listing.id).subscribe({
      next: full => {
        this.fill(full);
        this.editDialogRef.nativeElement.showModal();
      },
      error: error => this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminListings.loadError')), 'danger')
    });
  }

  closeEditDialog(): void {
    this.editDialogRef.nativeElement.close();
    this.generalErrors.set([]);
    this.load();
  }

  changeCategory(): void {
    this.setAttributes(this.form.value.categoryId ?? null, this.form.controls.attributes.getRawValue());
  }

  save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }
    const value = this.form.getRawValue();
    const command: SaveListing = {
      title: value.title,
      categoryId: Number(value.categoryId),
      description: value.description,
      price: value.price === null || (value.price as unknown) === '' ? null : Number(value.price),
      currency: value.currency,
      priceNote: value.priceNote || null,
      location: value.location,
      status: value.status,
      isFeatured: value.isFeatured,
      attributes: Object.entries(value.attributes)
        .filter(([, attributeValue]) => attributeValue !== null && String(attributeValue).trim() !== '')
        .map(([attributeId, attributeValue]) => ({ attributeId: Number(attributeId), value: String(attributeValue).trim() }))
    };
    if (this.isEditing) {
      this.catalog.updateListing(value.id, command).subscribe({
        next: () => {
          this.toasts.show(this.translate.instant('adminListings.saved'), 'success');
          this.closeEditDialog();
        },
        error: error => this.generalErrors.set(this.formErrors.apply(error, this.form).general)
      });
    } else {
      this.catalog.createListing(command).subscribe({
        next: created => {
          this.fill(created);
          this.toasts.show(this.translate.instant('adminListings.createdAddPhotos'), 'success');
        },
        error: error => this.generalErrors.set(this.formErrors.apply(error, this.form).general)
      });
    }
  }

  uploadPhotos(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    if (!files.length) {
      return;
    }
    this.uploading.set(true);
    this.catalog.uploadPhotos(this.form.value.id, files).subscribe({
      next: photos => {
        this.photos.set(photos);
        this.uploading.set(false);
        input.value = '';
      },
      error: error => {
        this.uploading.set(false);
        input.value = '';
        this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminListings.photoError')), 'danger');
      }
    });
  }

  movePhoto(index: number, target: number): void {
    const ids = this.photos().map(p => p.id);
    if (target < 0 || target >= ids.length) {
      return;
    }
    const [moved] = ids.splice(index, 1);
    ids.splice(target, 0, moved);
    this.catalog.reorderPhotos(this.form.value.id, ids).subscribe({
      next: photos => this.photos.set(photos),
      error: error => this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminListings.photoError')), 'danger')
    });
  }

  deletePhoto(photo: ListingPhoto): void {
    this.catalog.deletePhoto(this.form.value.id, photo.id).subscribe({
      next: photos => this.photos.set(photos),
      error: error => this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminListings.photoError')), 'danger')
    });
  }

  closeDeleteDialog(): void {
    this.deleteDialogRef.nativeElement.close();
    this.selected.set(null);
  }

  deleteConfirmed(): void {
    const id = this.selected()!.id;
    this.catalog.deleteListing(id).subscribe({
      next: () => {
        this.listings.update(items => items!.filter(i => i.id !== id));
        this.closeDeleteDialog();
      },
      error: error => {
        this.closeDeleteDialog();
        this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminListings.deleteError')), 'danger');
      }
    });
  }

  private load(): void {
    this.catalog.getManagedListings().subscribe({
      next: listings => this.listings.set(listings),
      error: error => console.error(error)
    });
  }

  private fill(listing: Listing | null): void {
    const values: Record<string, string> = {};
    for (const attribute of listing?.attributes ?? []) {
      values[String(attribute.attributeId)] = attribute.value;
    }
    this.form.reset({
      id: listing?.id ?? 0,
      title: listing?.title ?? '',
      categoryId: listing?.categoryId ?? null,
      status: listing?.status ?? 'draft',
      isFeatured: listing?.isFeatured ?? false,
      price: listing?.price ?? null,
      currency: listing?.currency ?? 'USD',
      priceNote: listing?.priceNote ?? '',
      location: listing?.location ?? '',
      description: listing?.description ?? ''
    });
    this.setAttributes(listing?.categoryId ?? null, values);
    this.photos.set(listing?.photos ?? []);
    this.generalErrors.set([]);
  }

  private setAttributes(categoryId: number | null, values: Record<string, string>): void {
    const definitions = this.categories().find(c => c.id === Number(categoryId))?.attributes ?? [];
    const record = this.form.controls.attributes;
    for (const name of Object.keys(record.controls)) {
      record.removeControl(name);
    }
    for (const definition of definitions) {
      record.addControl(String(definition.id), new FormControl(values[String(definition.id)] ?? ''));
    }
    this.editorAttributes.set(definitions);
  }

  private escape(value: unknown): string {
    return String(value ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  }
}
