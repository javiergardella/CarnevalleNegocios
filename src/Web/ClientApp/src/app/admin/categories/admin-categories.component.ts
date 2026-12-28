import { Component, ElementRef, OnInit, ViewChild, signal } from '@angular/core';
import { FormArray, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { ATTRIBUTE_TYPES, AttributeDefinition, AttributeType, CATEGORY_ICONS, Category, SaveCategory } from '../../catalog/catalog.models';
import { CatalogService } from '../../catalog/catalog.service';
import { camelKey, slugify } from '../../catalog/slug';
import { DataTableAction, DataTableActionEvent, DataTableColumn } from '../../shared/data-table/data-table.component';
import { FormErrorsService } from '../../shared/forms/form-errors.service';
import { ToastService } from '../../shared/toast/toast.service';

@Component({
  standalone: false,
  selector: 'app-admin-categories',
  templateUrl: './admin-categories.component.html'
})
export class AdminCategoriesComponent implements OnInit {
  @ViewChild('editDialog') editDialogRef: ElementRef<HTMLDialogElement>;
  @ViewChild('deleteDialog') deleteDialogRef: ElementRef<HTMLDialogElement>;

  readonly attributeTypes = ATTRIBUTE_TYPES;
  readonly icons = CATEGORY_ICONS;

  categories = signal<Category[] | null>(null);
  generalErrors = signal<string[]>([]);
  selected = signal<Category | null>(null);

  columns: DataTableColumn[] = [
    { data: 'sortOrder', title: 'adminCategories.order', width: '5rem' },
    { data: 'name', title: 'adminCategories.name' },
    { data: 'slug', title: 'adminCategories.slug' },
    { data: 'attributes', title: 'adminCategories.attributes', render: (value: AttributeDefinition[]) => String(value?.length ?? 0) },
    { data: 'listingCount', title: 'adminCategories.listings' }
  ];
  actions: DataTableAction[] = [
    { name: 'edit', label: 'common.edit', icon: 'pencil' },
    { name: 'delete', label: 'common.delete', icon: 'trash' }
  ];

  form = this.fb.group({
    id: [0],
    name: ['', [Validators.required, Validators.maxLength(80)]],
    slug: ['', [Validators.maxLength(80)]],
    icon: [CATEGORY_ICONS[0], [Validators.required]],
    description: ['', [Validators.maxLength(200)]],
    sortOrder: [0, [Validators.required, Validators.min(0)]],
    attributes: this.fb.array<FormGroup>([])
  });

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

  get attributes(): FormArray<FormGroup> {
    return this.form.controls.attributes;
  }

  ngOnInit(): void {
    this.load();
  }

  onAction(event: DataTableActionEvent): void {
    const category = event.row as Category;
    if (event.action === 'edit') {
      this.open(category);
    } else if (event.action === 'delete') {
      this.selected.set(category);
      this.deleteDialogRef.nativeElement.showModal();
    }
  }

  showNewDialog(): void {
    this.open(null);
  }

  closeEditDialog(): void {
    this.editDialogRef.nativeElement.close();
    this.generalErrors.set([]);
  }

  addAttribute(): void {
    this.attributes.push(this.attributeGroup(null));
  }

  removeAttribute(index: number): void {
    this.attributes.removeAt(index);
  }

  moveAttribute(index: number, target: number): void {
    if (target < 0 || target >= this.attributes.length) {
      return;
    }
    const group = this.attributes.at(index);
    this.attributes.removeAt(index);
    this.attributes.insert(target, group);
  }

  save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }
    const value = this.form.getRawValue();
    const command: SaveCategory = {
      name: value.name.trim(),
      slug: slugify(value.slug || value.name),
      icon: value.icon,
      description: value.description,
      sortOrder: Number(value.sortOrder),
      attributes: value.attributes.map(a => ({
        id: a['id'],
        name: a['name'].trim(),
        key: a['key'].trim() || camelKey(a['name']),
        type: a['type'] as AttributeType,
        unit: a['unit'].trim() || null,
        options: a['type'] === 'select' ? String(a['options']).split(',').map(o => o.trim()).filter(o => o.length) : [],
        isFilter: a['isFilter'],
        showOnCard: a['showOnCard']
      }))
    };
    const request = this.isEditing ? this.catalog.updateCategory(value.id, command) : this.catalog.createCategory(command);
    request.subscribe({
      next: () => {
        this.toasts.show(this.translate.instant('adminCategories.saved'), 'success');
        this.closeEditDialog();
        this.load();
      },
      error: error => this.generalErrors.set(this.formErrors.apply(error, this.form).general)
    });
  }

  closeDeleteDialog(): void {
    this.deleteDialogRef.nativeElement.close();
    this.selected.set(null);
  }

  deleteConfirmed(): void {
    const id = this.selected()!.id;
    this.catalog.deleteCategory(id).subscribe({
      next: () => {
        this.categories.update(items => items!.filter(i => i.id !== id));
        this.closeDeleteDialog();
      },
      error: error => {
        this.closeDeleteDialog();
        this.toasts.show(this.formErrors.firstMessage(error, this.translate.instant('adminCategories.deleteError')), 'danger');
      }
    });
  }

  private load(): void {
    this.catalog.getCategories().subscribe({
      next: categories => this.categories.set(categories),
      error: error => console.error(error)
    });
  }

  private open(category: Category | null): void {
    this.attributes.clear();
    for (const attribute of category?.attributes ?? []) {
      this.attributes.push(this.attributeGroup(attribute));
    }
    this.form.patchValue({
      id: category?.id ?? 0,
      name: category?.name ?? '',
      slug: category?.slug ?? '',
      icon: category?.icon ?? CATEGORY_ICONS[0],
      description: category?.description ?? '',
      sortOrder: category?.sortOrder ?? (this.categories()?.length ?? 0)
    });
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.generalErrors.set([]);
    this.editDialogRef.nativeElement.showModal();
    setTimeout(() => document.getElementById('name')?.focus(), 50);
  }

  private attributeGroup(attribute: AttributeDefinition | null): FormGroup {
    return this.fb.group({
      id: [attribute?.id ?? 0],
      name: [attribute?.name ?? '', [Validators.required, Validators.maxLength(60)]],
      key: [attribute?.key ?? '', [Validators.maxLength(60), Validators.pattern(/^[a-zA-Z][a-zA-Z0-9]*$/)]],
      type: [attribute?.type ?? 'text', [Validators.required]],
      unit: [attribute?.unit ?? '', [Validators.maxLength(20)]],
      options: [(attribute?.options ?? []).join(', ')],
      isFilter: [attribute?.isFilter ?? false],
      showOnCard: [attribute?.showOnCard ?? false]
    });
  }
}
