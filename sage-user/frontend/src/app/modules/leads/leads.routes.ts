import { Routes } from '@angular/router';

/** /leads — Lead Records (every sales user), /leads/new — Add New Lead, /leads/:id — Details of Lead No. */
export const leadRoutes: Routes = [
  {
    path: '',
    title: 'Lead Records - Sage Sales',
    loadComponent: () => import('./leads-list/leads-list.component').then((m) => m.LeadsList),
  },
  {
    path: 'new',
    title: 'Add New Lead - Sage Sales',
    loadComponent: () => import('./lead-new/lead-new.component').then((m) => m.LeadNew),
  },
  {
    path: ':id',
    title: 'Lead - Sage Sales',
    loadComponent: () => import('./lead-details/lead-details.component').then((m) => m.LeadDetails),
  },
];
