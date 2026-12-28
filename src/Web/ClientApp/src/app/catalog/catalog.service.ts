import { Inject, Injectable, Optional } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { API_BASE_URL } from '../web-api-client';
import {
  Category, CreateInquiry, Inquiry, InquiryStatus, Listing, ListingPhoto, ListingSearch, ListingSummary, ListingsPage,
  SaveCategory, SaveListing
} from './catalog.models';

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly baseUrl: string;

  constructor(private http: HttpClient, @Optional() @Inject(API_BASE_URL) baseUrl: string | null) {
    this.baseUrl = baseUrl ?? '';
  }

  getCategories(): Observable<Category[]> {
    return this.handle(this.http.get<Category[]>(this.url('Categories')));
  }

  createCategory(category: SaveCategory): Observable<Category> {
    return this.handle(this.http.post<Category>(this.url('Categories'), category));
  }

  updateCategory(id: number, category: SaveCategory): Observable<Category> {
    return this.handle(this.http.put<Category>(this.url(`Categories/${id}`), category));
  }

  deleteCategory(id: number): Observable<void> {
    return this.handle(this.http.delete<void>(this.url(`Categories/${id}`)));
  }

  searchListings(search: ListingSearch): Observable<ListingsPage> {
    let params = new HttpParams();
    for (const key of ['category', 'q', 'location', 'minPrice', 'maxPrice', 'sort'] as const) {
      const value = search[key];
      if (value) {
        params = params.set(key, value);
      }
    }
    if (search.featured) {
      params = params.set('featured', 'true');
    }
    for (const [key, value] of Object.entries(search.attributes ?? {})) {
      if (value) {
        params = params.set(`a.${key}`, value);
      }
    }
    return this.handle(this.http.get<ListingsPage>(this.url('Listings'), { params }));
  }

  getManagedListings(): Observable<ListingSummary[]> {
    return this.handle(this.http.get<ListingSummary[]>(this.url('Listings/manage')));
  }

  getManagedListing(id: number): Observable<Listing> {
    return this.handle(this.http.get<Listing>(this.url(`Listings/manage/${id}`)));
  }

  getListing(id: number): Observable<Listing> {
    return this.handle(this.http.get<Listing>(this.url(`Listings/${id}`)));
  }

  createListing(listing: SaveListing): Observable<Listing> {
    return this.handle(this.http.post<Listing>(this.url('Listings'), listing));
  }

  updateListing(id: number, listing: SaveListing): Observable<Listing> {
    return this.handle(this.http.put<Listing>(this.url(`Listings/${id}`), listing));
  }

  deleteListing(id: number): Observable<void> {
    return this.handle(this.http.delete<void>(this.url(`Listings/${id}`)));
  }

  uploadPhotos(listingId: number, files: File[]): Observable<ListingPhoto[]> {
    const form = new FormData();
    for (const file of files) {
      form.append('files', file, file.name);
    }
    return this.handle(this.http.post<ListingPhoto[]>(this.url(`Listings/${listingId}/photos`), form));
  }

  reorderPhotos(listingId: number, photoIds: number[]): Observable<ListingPhoto[]> {
    return this.handle(this.http.put<ListingPhoto[]>(this.url(`Listings/${listingId}/photos/order`), { photoIds }));
  }

  deletePhoto(listingId: number, photoId: number): Observable<ListingPhoto[]> {
    return this.handle(this.http.delete<ListingPhoto[]>(this.url(`Listings/${listingId}/photos/${photoId}`)));
  }

  createInquiry(inquiry: CreateInquiry): Observable<Inquiry> {
    return this.handle(this.http.post<Inquiry>(this.url('Inquiries'), inquiry));
  }

  getInquiries(): Observable<Inquiry[]> {
    return this.handle(this.http.get<Inquiry[]>(this.url('Inquiries')));
  }

  setInquiryStatus(id: number, status: InquiryStatus): Observable<Inquiry> {
    return this.handle(this.http.put<Inquiry>(this.url(`Inquiries/${id}/status`), { status }));
  }

  deleteInquiry(id: number): Observable<void> {
    return this.handle(this.http.delete<void>(this.url(`Inquiries/${id}`)));
  }

  private url(path: string): string {
    return `${this.baseUrl}/api/${path}`;
  }

  private handle<T>(source: Observable<T>): Observable<T> {
    return source.pipe(
      catchError((error: HttpErrorResponse) => throwError(() => ({ status: error.status, response: error.error })))
    );
  }
}
