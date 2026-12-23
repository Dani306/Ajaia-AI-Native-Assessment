import type { Routes } from '@angular/router';
import { requireSignIn } from './core/auth.guard';
import { Dashboard } from './dashboard/dashboard';
import { Login } from './login/login';
import { Shell } from './shell/shell';

export const routes: Routes = [
  { path: 'login', component: Login, title: 'Sign in · Ajaia Docs' },
  {
    path: '',
    component: Shell,
    canActivate: [requireSignIn],
    children: [
      { path: '', component: Dashboard, data: { view: 'recent' }, title: 'Ajaia Docs' },
      { path: 'mine', component: Dashboard, data: { view: 'mine' }, title: 'My documents · Ajaia Docs' },
      { path: 'shared', component: Dashboard, data: { view: 'shared' }, title: 'Shared with me · Ajaia Docs' },
    ],
  },
  {
    path: 'documents/:id',
    canActivate: [requireSignIn],
    title: 'Ajaia Docs',
    loadChildren: () => import('./editor/routes'), // keeps the editor out of the first download
  },
  { path: '**', redirectTo: '' },
];
