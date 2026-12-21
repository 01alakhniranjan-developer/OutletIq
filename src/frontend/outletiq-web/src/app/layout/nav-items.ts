import { HEAD_OFFICE_ROLES, MANAGER_ROLES, Role } from '@core/models';

export interface NavItem {
  label: string;
  path: string;
  /** Empty = every signed-in role. Must match the roles on the route itself. */
  roles: readonly Role[];
}

/** Sidebar links. Kept next to the routes' role lists so they are easy to keep in sync. */
export const NAV_ITEMS: readonly NavItem[] = [
  { label: 'Dashboard', path: '/dashboard', roles: MANAGER_ROLES },
  { label: 'POS', path: '/pos', roles: [] },
  { label: 'Bills', path: '/bills', roles: [] },
  { label: 'Stock', path: '/stock', roles: [] },
  { label: 'Day close', path: '/day-close', roles: MANAGER_ROLES },
  { label: 'AI assistant', path: '/ai', roles: MANAGER_ROLES },
  { label: 'Prices', path: '/admin/prices', roles: HEAD_OFFICE_ROLES },
  { label: 'Outlets', path: '/admin/outlets', roles: ['Admin'] },
  { label: 'Items', path: '/admin/items', roles: ['Admin'] },
  { label: 'Users', path: '/admin/users', roles: ['Admin'] },
  { label: 'Audit log', path: '/audit', roles: HEAD_OFFICE_ROLES },
];
