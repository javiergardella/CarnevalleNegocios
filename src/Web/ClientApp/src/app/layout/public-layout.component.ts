import { Component, HostListener, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder } from '@angular/forms';
import { ActivatedRoute, NavigationEnd, Router } from '@angular/router';
import { filter, map } from 'rxjs/operators';
import { TranslateService } from '@ngx-translate/core';
import { AuthService } from 'src/api-authorization/auth.service';
import { BRANDING, whatsappUrl } from '../branding';
import { Category } from '../catalog/catalog.models';
import { CatalogService } from '../catalog/catalog.service';
import { LanguageService } from '../i18n/language.service';

@Component({
  standalone: false,
  selector: 'app-public-layout',
  templateUrl: './public-layout.component.html'
})
export class PublicLayoutComponent implements OnInit {
  readonly branding = BRANDING;
  readonly year = new Date().getFullYear();

  categories = signal<Category[]>([]);
  scrolled = signal(false);
  currentUser = toSignal(this.authService.currentUser$, { initialValue: null });
  searchForm = this.fb.group({ q: [''] });
  isHome = toSignal(
    this.router.events.pipe(filter(event => event instanceof NavigationEnd), map(() => this.atHome())),
    { initialValue: this.atHome() }
  );

  constructor(
    private authService: AuthService,
    private catalog: CatalogService,
    private fb: FormBuilder,
    private router: Router,
    private route: ActivatedRoute,
    private translate: TranslateService,
    public language: LanguageService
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
    this.route.queryParamMap.subscribe(params => this.searchForm.setValue({ q: params.get('q') ?? '' }));
  }

  @HostListener('window:scroll')
  onScroll(): void {
    this.scrolled.set(window.scrollY > 24);
  }

  private atHome(): boolean {
    return this.router.url.split(/[?#]/)[0] === '/';
  }

  search(): void {
    const q = (this.searchForm.value.q ?? '').trim();
    this.router.navigate(['/publicaciones'], { queryParams: q ? { q } : {} });
  }
}
