import { Routes } from '@angular/router';
import { PermissionGuard } from '../../services/permission/permission.guard';
import { Perm } from '../../shared/enumarations/permission-codes';

/** /settings — application settings, and /settings/masters — the order-form lists (change both with Setting.Edit). */
export const settingRoutes: Routes = [
  {
    path: '',
    title: 'Settings - Sage Admin',
    data: { access_perms: [Perm.SettingView] },
    canActivate: [PermissionGuard],
    loadComponent: () => import('./settings-list/settings-list.component').then((m) => m.SettingsList),
  },
  {
    path: 'masters',
    title: 'Lists - Sage Admin',
    data: { access_perms: [Perm.SettingView], title: 'Lists' },
    canActivate: [PermissionGuard],
    loadComponent: () => import('./masters-list/masters-list.component').then((m) => m.MastersList),
  },
  {
    path: 'lead-lists',
    title: 'Lead lists - Sage Admin',
    data: { access_perms: [Perm.SettingView], title: 'Lead lists' },
    canActivate: [PermissionGuard],
    loadComponent: () => import('./lead-lists/lead-lists.component').then((m) => m.LeadLists),
  },
  {
    path: 'places',
    title: 'States and cities - Sage Admin',
    data: { access_perms: [Perm.SettingView], title: 'States and cities' },
    canActivate: [PermissionGuard],
    loadComponent: () => import('./places/places.component').then((m) => m.Places),
  },
];
