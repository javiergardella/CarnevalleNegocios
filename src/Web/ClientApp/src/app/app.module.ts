import { APP_ID, NgModule, inject, provideAppInitializer } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import {
  LucideAngularModule, Sun, Moon, Laptop, Plus, Settings, MoreHorizontal, Pencil, Trash2, House, Tags, Box,
  Shield, Users, Layers, Menu, PanelLeftClose, PanelLeftOpen, LockKeyhole, User, Check, Search, Phone, Mail, MapPin,
  ChevronLeft, ChevronRight, Tractor, Beef, Building2, Car, Star, Image, ArrowLeft, ArrowRight, ArrowUp, ArrowDown, Inbox, ExternalLink,
  LayoutDashboard, Share2, List
} from 'lucide-angular';
import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { TranslatePipe, provideTranslateService } from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';
import { LanguageService, DEFAULT_LANGUAGE } from './i18n/language.service';

import { AppComponent } from './app.component';
import { SidebarComponent } from './layout/sidebar.component';
import { HeaderComponent } from './layout/header.component';
import { AdminLayoutComponent } from './layout/admin-layout.component';
import { PublicLayoutComponent } from './layout/public-layout.component';
import { HomeComponent } from './home/home.component';
import { ListingsComponent } from './listings/listings.component';
import { ListingDetailComponent } from './listings/listing-detail.component';
import { ContactComponent } from './contact/contact.component';
import { ListingCardComponent } from './catalog/listing-card.component';
import { InquiryFormComponent } from './catalog/inquiry-form.component';
import { AttributeValueComponent } from './catalog/attribute-value.component';
import { PricePipe } from './catalog/price.pipe';
import { BrandMarkComponent } from './shared/brand-mark.component';
import { WhatsappIconComponent } from './shared/whatsapp-icon.component';
import { AdminListingsComponent } from './admin/listings/admin-listings.component';
import { AdminCategoriesComponent } from './admin/categories/admin-categories.component';
import { AdminInquiriesComponent } from './admin/inquiries/admin-inquiries.component';
import { RolesComponent } from './roles/roles.component';
import { UsersComponent } from './users/users.component';
import { AccessControlComponent } from './access-control/access-control.component';
import { YearSelectorComponent } from './shared/year-selector/year-selector.component';
import { ToastComponent } from './shared/toast/toast.component';
import { DataTableComponent } from './shared/data-table/data-table.component';
import { FieldErrorComponent } from './shared/forms/field-error.component';
import { InvalidDirective } from './shared/forms/invalid.directive';
import { ThemeToggleComponent } from './theme-toggle/theme-toggle.component';
import { API_BASE_URL } from './web-api-client';
import { AuthorizeInterceptor } from 'src/api-authorization/authorize.interceptor';
import { LoginComponent } from 'src/api-authorization/login/login.component';
import { AuthGuard } from 'src/api-authorization/auth.guard';
import { AuthService } from 'src/api-authorization/auth.service';

export function getApiBaseUrl(): string {
  const url = document.getElementsByTagName('base')[0].href;
  return url.endsWith('/') ? url.slice(0, -1) : url;
}

@NgModule({
    declarations: [
        AppComponent,
        SidebarComponent,
        HeaderComponent,
        AdminLayoutComponent,
        PublicLayoutComponent,
        HomeComponent,
        ListingsComponent,
        ListingDetailComponent,
        ContactComponent,
        ListingCardComponent,
        InquiryFormComponent,
        AttributeValueComponent,
        PricePipe,
        BrandMarkComponent,
        WhatsappIconComponent,
        AdminListingsComponent,
        AdminCategoriesComponent,
        AdminInquiriesComponent,
        RolesComponent,
        UsersComponent,
        AccessControlComponent,
        YearSelectorComponent,
        ToastComponent,
        DataTableComponent,
        FieldErrorComponent,
        InvalidDirective,
        ThemeToggleComponent,
        LoginComponent
    ],
    bootstrap: [AppComponent],
    imports: [
        BrowserModule,
        FormsModule,
        ReactiveFormsModule,
        LucideAngularModule.pick({
            Sun, Moon, Laptop, Plus, Settings, MoreHorizontal, Pencil, Trash2, House, Tags, Box, Shield, Users,
            Layers, Menu, PanelLeftClose, PanelLeftOpen, LockKeyhole, User, Check, Search, Phone, Mail, MapPin, ChevronLeft,
            ChevronRight, Tractor, Beef, Building2, Car, Star, Image, ArrowLeft, ArrowRight, ArrowUp, ArrowDown, Inbox, ExternalLink,
            LayoutDashboard, Share2, List
        }),
        TranslatePipe,
        RouterModule.forRoot([
            {
                path: 'admin',
                component: AdminLayoutComponent,
                canActivate: [AuthGuard],
                children: [
                    { path: '', redirectTo: 'listings', pathMatch: 'full' },
                    { path: 'listings', component: AdminListingsComponent },
                    { path: 'categories', component: AdminCategoriesComponent },
                    { path: 'inquiries', component: AdminInquiriesComponent },
                    { path: 'users', component: UsersComponent },
                    { path: 'roles', component: RolesComponent },
                    { path: 'access-control', component: AccessControlComponent }
                ]
            },
            {
                path: '',
                component: PublicLayoutComponent,
                children: [
                    { path: '', component: HomeComponent, pathMatch: 'full' },
                    { path: 'publicaciones', component: ListingsComponent },
                    { path: 'publicaciones/:id', component: ListingDetailComponent },
                    { path: 'publicaciones/:id/:slug', component: ListingDetailComponent },
                    { path: 'contacto', component: ContactComponent },
                    { path: 'login', component: LoginComponent },
                    { path: '**', redirectTo: '' }
                ]
            }
        ], { scrollPositionRestoration: 'enabled' })
    ],
    providers: [
        { provide: APP_ID, useValue: 'ng-cli-universal' },
        provideTranslateService({
            loader: provideTranslateHttpLoader({ prefix: './assets/i18n/', suffix: '.json' }),
            fallbackLang: DEFAULT_LANGUAGE,
            lang: DEFAULT_LANGUAGE
        }),
        { provide: HTTP_INTERCEPTORS, useClass: AuthorizeInterceptor, multi: true },
        { provide: API_BASE_URL, useFactory: getApiBaseUrl, deps: [] },
        provideAppInitializer(() => inject(LanguageService).init()),
        provideAppInitializer(() => inject(AuthService).initialize()),
        provideHttpClient(withInterceptorsFromDi())
    ]
})
export class AppModule { }
