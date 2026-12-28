import { Component, OnInit, signal } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { BRANDING, whatsappUrl } from '../branding';
import { Category, ListingSummary } from '../catalog/catalog.models';
import { CatalogService } from '../catalog/catalog.service';

@Component({
  standalone: false,
  selector: 'app-home',
  templateUrl: './home.component.html'
})
export class HomeComponent implements OnInit {
  readonly branding = BRANDING;
  readonly categoryImages: Record<string, string> = {
    propiedades: 'assets/site/rubro-propiedades.jpg',
    hacienda: 'assets/site/rubro-hacienda.jpg',
    'vehiculos-y-maquinaria': 'assets/site/rubro-vehiculos-y-maquinaria.jpg'
  };

  categories = signal<Category[]>([]);
  featured = signal<ListingSummary[] | null>(null);
  searchForm = this.fb.group({ q: [''] });

  constructor(
    private catalog: CatalogService,
    private fb: FormBuilder,
    private router: Router,
    private translate: TranslateService
  ) {}

  get whatsappLink(): string {
    return whatsappUrl(this.translate.instant('public.whatsappGreeting'));
  }

  get phoneLink(): string {
    return 'tel:' + this.branding.contact.phone.replace(/[^+\d]/g, '');
  }

  ngOnInit(): void {
    this.catalog.getCategories().subscribe({
      next: categories => this.categories.set(categories),
      error: error => console.error(error)
    });
    this.catalog.searchListings({ featured: true }).subscribe({
      next: page => this.featured.set(page.items),
      error: error => {
        console.error(error);
        this.featured.set([]);
      }
    });
  }

  search(): void {
    const q = (this.searchForm.value.q ?? '').trim();
    this.router.navigate(['/publicaciones'], { queryParams: q ? { q } : {} });
  }
}
