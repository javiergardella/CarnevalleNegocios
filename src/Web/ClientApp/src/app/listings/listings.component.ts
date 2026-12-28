import { Component, OnDestroy, OnInit, computed, signal } from '@angular/core';
import { FormBuilder, FormControl } from '@angular/forms';
import { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { Subscription, combineLatest } from 'rxjs';
import { Category, LISTING_SORTS, ListingSearch, ListingSort, ListingsPage } from '../catalog/catalog.models';
import { CatalogService } from '../catalog/catalog.service';

const BOUND_SEPARATOR = '__';

@Component({
  standalone: false,
  selector: 'app-listings',
  templateUrl: './listings.component.html'
})
export class ListingsComponent implements OnInit, OnDestroy {
  readonly sorts = LISTING_SORTS;

  categories = signal<Category[]>([]);
  category = signal<Category | null>(null);
  query = signal('');
  page = signal<ListingsPage | null>(null);
  filterAttributes = computed(() => (this.category()?.attributes ?? []).filter(a => a.isFilter));

  form = this.fb.group({
    category: [''],
    q: [''],
    location: [''],
    minPrice: [''],
    maxPrice: [''],
    sort: ['newest' as ListingSort],
    attributes: this.fb.record<any>({})
  });

  private subscription: Subscription | null = null;
  private searchSubscription: Subscription | null = null;

  constructor(
    private catalog: CatalogService,
    private fb: FormBuilder,
    private route: ActivatedRoute,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.subscription = combineLatest([this.catalog.getCategories(), this.route.queryParamMap]).subscribe({
      next: ([categories, params]) => this.load(categories, params),
      error: error => console.error(error)
    });
  }

  ngOnDestroy(): void {
    this.subscription?.unsubscribe();
    this.searchSubscription?.unsubscribe();
  }

  apply(): void {
    this.router.navigate(['/publicaciones'], { queryParams: this.toQueryParams() });
  }

  changeCategory(): void {
    const { category, q } = this.form.getRawValue();
    const queryParams: Params = {};
    if (category) {
      queryParams['category'] = category;
    }
    if ((q ?? '').trim()) {
      queryParams['q'] = q.trim();
    }
    this.router.navigate(['/publicaciones'], { queryParams });
  }

  clear(): void {
    this.router.navigate(['/publicaciones']);
  }

  private load(categories: Category[], params: ParamMap): void {
    const category = categories.find(c => c.slug === params.get('category')) ?? null;
    const attributes = this.form.controls.attributes;
    for (const name of Object.keys(attributes.controls)) {
      attributes.removeControl(name);
    }
    for (const attribute of (category?.attributes ?? []).filter(a => a.isFilter)) {
      if (attribute.type === 'number') {
        attributes.addControl(attribute.key + BOUND_SEPARATOR + 'min', new FormControl(params.get(`a.${attribute.key}.min`) ?? ''));
        attributes.addControl(attribute.key + BOUND_SEPARATOR + 'max', new FormControl(params.get(`a.${attribute.key}.max`) ?? ''));
      } else if (attribute.type === 'boolean') {
        attributes.addControl(attribute.key, new FormControl(params.get(`a.${attribute.key}`) === 'true'));
      } else {
        attributes.addControl(attribute.key, new FormControl(params.get(`a.${attribute.key}`) ?? ''));
      }
    }
    this.form.patchValue({
      category: category?.slug ?? '',
      q: params.get('q') ?? '',
      location: params.get('location') ?? '',
      minPrice: params.get('minPrice') ?? '',
      maxPrice: params.get('maxPrice') ?? '',
      sort: (params.get('sort') as ListingSort) ?? 'newest'
    });
    this.categories.set(categories);
    this.category.set(category);
    this.query.set(params.get('q') ?? '');

    const search: ListingSearch = {
      category: category?.slug,
      q: params.get('q') ?? undefined,
      location: params.get('location') ?? undefined,
      minPrice: params.get('minPrice') ?? undefined,
      maxPrice: params.get('maxPrice') ?? undefined,
      sort: (params.get('sort') as ListingSort) ?? undefined,
      attributes: {}
    };
    for (const name of params.keys.filter(k => k.startsWith('a.'))) {
      search.attributes![name.slice(2)] = params.get(name) ?? '';
    }
    this.searchSubscription?.unsubscribe();
    this.page.set(null);
    this.searchSubscription = this.catalog.searchListings(search).subscribe({
      next: page => this.page.set(page),
      error: error => {
        console.error(error);
        this.page.set({ items: [], total: 0 });
      }
    });
  }

  private toQueryParams(): Params {
    const value = this.form.getRawValue();
    const params: Params = {};
    for (const key of ['category', 'q', 'location', 'minPrice', 'maxPrice'] as const) {
      const text = String(value[key] ?? '').trim();
      if (text) {
        params[key] = text;
      }
    }
    if (value.sort && value.sort !== 'newest') {
      params['sort'] = value.sort;
    }
    for (const [name, raw] of Object.entries(value.attributes ?? {})) {
      if (raw === null || raw === undefined || raw === '' || raw === false) {
        continue;
      }
      const [key, bound] = name.split(BOUND_SEPARATOR);
      params[bound ? `a.${key}.${bound}` : `a.${key}`] = String(raw);
    }
    return params;
  }
}
