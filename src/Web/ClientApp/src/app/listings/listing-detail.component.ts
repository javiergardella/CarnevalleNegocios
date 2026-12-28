import { Component, OnDestroy, OnInit, computed, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { EMPTY, Subscription } from 'rxjs';
import { catchError, switchMap } from 'rxjs/operators';
import { BRANDING, whatsappUrl } from '../branding';
import { Listing } from '../catalog/catalog.models';
import { CatalogService } from '../catalog/catalog.service';
import { ToastService } from '../shared/toast/toast.service';

@Component({
  standalone: false,
  selector: 'app-listing-detail',
  templateUrl: './listing-detail.component.html'
})
export class ListingDetailComponent implements OnInit, OnDestroy {
  readonly branding = BRANDING;

  listing = signal<Listing | null>(null);
  notFound = signal(false);
  photoIndex = signal(0);
  currentPhoto = computed(() => this.listing()?.photos[this.photoIndex()] ?? null);

  private subscription: Subscription | null = null;

  constructor(
    private catalog: CatalogService,
    private route: ActivatedRoute,
    private title: Title,
    private translate: TranslateService,
    private toasts: ToastService
  ) {}

  get pageUrl(): string {
    return window.location.href;
  }

  get inquiryMessage(): string {
    const listing = this.listing();
    return listing ? this.translate.instant('listing.inquiryMessage', { title: listing.title }) : '';
  }

  get whatsappLink(): string {
    return whatsappUrl(`${this.inquiryMessage} ${this.pageUrl}`);
  }

  get phoneLink(): string {
    return 'tel:' + this.branding.contact.phone.replace(/[^+\d]/g, '');
  }

  ngOnInit(): void {
    this.subscription = this.route.paramMap.pipe(
      switchMap(params => {
        this.listing.set(null);
        this.notFound.set(false);
        this.photoIndex.set(0);
        return this.catalog.getListing(Number(params.get('id'))).pipe(
          catchError(() => {
            this.notFound.set(true);
            return EMPTY;
          })
        );
      })
    ).subscribe(listing => {
      this.listing.set(listing);
      this.title.setTitle(`${listing.title} · ${BRANDING.name}`);
    });
  }

  ngOnDestroy(): void {
    this.subscription?.unsubscribe();
    this.title.setTitle(BRANDING.name);
  }

  showPhoto(index: number): void {
    const total = this.listing()?.photos.length ?? 0;
    if (total) {
      this.photoIndex.set((index + total) % total);
    }
  }

  async share(): Promise<void> {
    const listing = this.listing();
    if (!listing) {
      return;
    }
    try {
      if (navigator.share) {
        await navigator.share({ title: listing.title, url: this.pageUrl });
      } else {
        await navigator.clipboard.writeText(this.pageUrl);
        this.toasts.show(this.translate.instant('listing.linkCopied'), 'success');
      }
    } catch {
    }
  }
}
