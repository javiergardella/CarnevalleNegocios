export type AttributeType = 'text' | 'number' | 'boolean' | 'select';
export type ListingStatus = 'draft' | 'published' | 'closed';
export type Currency = 'USD' | 'ARS';
export type InquiryStatus = 'new' | 'handled';
export type ListingSort = 'newest' | 'priceAsc' | 'priceDesc';

export const ATTRIBUTE_TYPES: AttributeType[] = ['text', 'number', 'boolean', 'select'];
export const LISTING_STATUSES: ListingStatus[] = ['draft', 'published', 'closed'];
export const CURRENCIES: Currency[] = ['USD', 'ARS'];
export const LISTING_SORTS: ListingSort[] = ['newest', 'priceAsc', 'priceDesc'];
export const CATEGORY_ICONS: string[] = ['building-2', 'beef', 'tractor', 'car', 'tags', 'box'];

export interface AttributeDefinition {
  id: number;
  categoryId: number;
  key: string;
  name: string;
  type: AttributeType;
  unit: string | null;
  options: string[];
  isFilter: boolean;
  showOnCard: boolean;
  sortOrder: number;
}

export interface Category {
  id: number;
  name: string;
  slug: string;
  icon: string;
  description: string;
  sortOrder: number;
  listingCount: number;
  attributes: AttributeDefinition[];
}

export interface SaveAttributeDefinition {
  id: number;
  key: string;
  name: string;
  type: AttributeType;
  unit: string | null;
  options: string[];
  isFilter: boolean;
  showOnCard: boolean;
}

export interface SaveCategory {
  name: string;
  slug: string;
  icon: string;
  description: string;
  sortOrder: number;
  attributes: SaveAttributeDefinition[];
}

export interface ListingPhoto {
  id: number;
  thumbnailUrl: string;
  mediumUrl: string;
  sortOrder: number;
}

export interface ListingAttributeValue {
  attributeId: number;
  key: string;
  name: string;
  type: AttributeType;
  unit: string | null;
  value: string;
}

export interface ListingSummary {
  id: number;
  title: string;
  slug: string;
  categoryId: number;
  categoryName: string;
  categorySlug: string;
  price: number | null;
  currency: Currency;
  priceNote: string | null;
  location: string;
  status: ListingStatus;
  isFeatured: boolean;
  createdAt: string;
  coverUrl: string | null;
  highlights: ListingAttributeValue[];
}

export interface Listing extends ListingSummary {
  description: string;
  photos: ListingPhoto[];
  attributes: ListingAttributeValue[];
}

export interface ListingSearch {
  category?: string;
  q?: string;
  location?: string;
  minPrice?: string;
  maxPrice?: string;
  featured?: boolean;
  sort?: ListingSort;
  attributes?: Record<string, string>;
}

export interface ListingsPage {
  items: ListingSummary[];
  total: number;
}

export interface SaveListingAttribute {
  attributeId: number;
  value: string;
}

export interface SaveListing {
  title: string;
  categoryId: number;
  description: string;
  price: number | null;
  currency: Currency;
  priceNote: string | null;
  location: string;
  status: ListingStatus;
  isFeatured: boolean;
  attributes: SaveListingAttribute[];
}

export interface Inquiry {
  id: number;
  listingId: number | null;
  listingTitle: string | null;
  name: string;
  phone: string;
  email: string;
  message: string;
  status: InquiryStatus;
  createdAt: string;
}

export interface CreateInquiry {
  listingId: number | null;
  name: string;
  phone: string;
  email: string;
  message: string;
}
