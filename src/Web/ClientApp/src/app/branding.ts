export interface BrandingContact {
  phone: string;
  whatsapp: string;
  email: string;
  address: string;
}

export interface Branding {
  name: string;
  logoUrl: string | null;
  contact: BrandingContact;
}

export const BRANDING: Branding = {
  name: 'Daniel Carnevale Negocios',
  logoUrl: null,
  contact: {
    phone: '+54 9 2342 41-1355',
    whatsapp: '5492342411355',
    email: 'daki102@hotmail.com',
    address: 'San Martín 1640'
  }
};

export function whatsappUrl(message: string): string {
  return `https://wa.me/${BRANDING.contact.whatsapp}?text=${encodeURIComponent(message)}`;
}
