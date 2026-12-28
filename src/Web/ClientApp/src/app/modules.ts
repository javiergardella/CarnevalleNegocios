import { Permissions } from './permissions';

export interface AppModule {
  title: string;
  path: string;
  icon: string;
  section: string;
  permission?: Permissions;
  requiresAuth?: boolean;
}

export const APP_MODULES: AppModule[] = [
  { title: 'modules.listings', path: '/admin/listings', icon: 'list', section: 'sections.catalog', permission: Permissions.ManageListings },
  { title: 'modules.categories', path: '/admin/categories', icon: 'tags', section: 'sections.catalog', permission: Permissions.ManageCategories },
  { title: 'modules.inquiries', path: '/admin/inquiries', icon: 'inbox', section: 'sections.catalog', permission: Permissions.ManageInquiries },
  { title: 'modules.users', path: '/admin/users', icon: 'users', section: 'sections.security', permission: Permissions.ManageSecurity },
  { title: 'modules.roles', path: '/admin/roles', icon: 'shield', section: 'sections.security', permission: Permissions.ManageSecurity },
  { title: 'modules.accessControl', path: '/admin/access-control', icon: 'lock-keyhole', section: 'sections.security', permission: Permissions.ManageSecurity }
];
