export enum Permissions {
  None = 0,
  ManageSecurity = 16,
  ManageListings = 32,
  ManageCategories = 64,
  ManageInquiries = 128,
  All = -1
}

export function hasPermission(granted: number, required: Permissions): boolean {
  return (granted & required) === required;
}

export function permissionLabelKey(id: number): string {
  return 'permissions.' + (Permissions[id] ?? id);
}
