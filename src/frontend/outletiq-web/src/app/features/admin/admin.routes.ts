import { Routes } from '@angular/router';
import { roleGuard } from '@core/auth/role.guard';
import { HEAD_OFFICE_ROLES } from '@core/models';

/** Master-data screens. Loaded as one lazy chunk via loadChildren. */
export const ADMIN_ROUTES: Routes = [
  {
    path: 'outlets',
    title: 'Outlets · OutletIQ',
    canActivate: [roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () => import('./outlets-page').then((m) => m.OutletsPage),
  },
  {
    path: 'items',
    title: 'Items · OutletIQ',
    canActivate: [roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () => import('./items-page').then((m) => m.ItemsPage),
  },
  {
    path: 'prices',
    title: 'Prices · OutletIQ',
    canActivate: [roleGuard],
    data: { roles: HEAD_OFFICE_ROLES },
    loadComponent: () => import('./prices-page').then((m) => m.PricesPage),
  },
  {
    path: 'users',
    title: 'Users · OutletIQ',
    canActivate: [roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () => import('./users-page').then((m) => m.UsersPage),
  },
  { path: '', pathMatch: 'full', redirectTo: 'outlets' },
];
