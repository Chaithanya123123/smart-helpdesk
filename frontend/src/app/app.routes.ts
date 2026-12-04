import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards';

// Feature pages are lazy loaded: each becomes its own JS chunk.
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Sign in · Smart Helpdesk',
    loadComponent: () => import('./features/auth/login').then((m) => m.Login),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    title: 'Register · Smart Helpdesk',
    loadComponent: () => import('./features/auth/register').then((m) => m.Register),
  },
  {
    path: '',
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'tickets' },
      {
        path: 'tickets',
        title: 'Tickets · Smart Helpdesk',
        loadComponent: () => import('./features/tickets/ticket-list').then((m) => m.TicketList),
      },
      {
        path: 'tickets/new',
        title: 'New ticket · Smart Helpdesk',
        loadComponent: () => import('./features/tickets/ticket-form').then((m) => m.TicketForm),
      },
      {
        path: 'tickets/:id',
        title: 'Ticket · Smart Helpdesk',
        loadComponent: () => import('./features/tickets/ticket-detail').then((m) => m.TicketDetail),
      },
      {
        path: 'tickets/:id/edit',
        title: 'Edit ticket · Smart Helpdesk',
        loadComponent: () => import('./features/tickets/ticket-form').then((m) => m.TicketForm),
      },
      {
        path: 'dashboard',
        title: 'Dashboard · Smart Helpdesk',
        canActivate: [roleGuard('Agent', 'Admin')],
        loadComponent: () => import('./features/dashboard/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'admin/users',
        title: 'Users · Smart Helpdesk',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/admin/users').then((m) => m.Users),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
