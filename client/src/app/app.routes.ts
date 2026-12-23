import { Routes } from '@angular/router';
import { adminOnly, signedIn } from './core/auth';
import { Resource, resourcePaths } from './core/models';
const entityRoutes: Routes = (Object.keys(resourcePaths) as Resource[]).flatMap((resource) => {
  const path = resourcePaths[resource].slice(1);
  return [
    {
      path,
      loadComponent: () => import('./pages/records').then((m) => m.Records),
      canActivate: [signedIn],
      data: { resource },
    },
    {
      path: `${path}/new`,
      loadComponent: () => import('./pages/record').then((m) => m.RecordPage),
      canActivate: [adminOnly],
      data: { resource, mode: 'new' },
    },
    {
      path: `${path}/:id/edit`,
      loadComponent: () => import('./pages/record').then((m) => m.RecordPage),
      canActivate: [adminOnly],
      data: { resource, mode: 'edit' },
    },
    {
      path: `${path}/:id`,
      loadComponent: () => import('./pages/record').then((m) => m.RecordPage),
      canActivate: [signedIn],
      data: { resource, mode: 'view' },
    },
  ];
});
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'assessment' },
  { path: 'login', loadComponent: () => import('./pages/login').then((m) => m.Login) },
  {
    path: 'assessment',
    loadComponent: () => import('./pages/assessment').then((m) => m.AssessmentPage),
    canActivate: [signedIn],
  },
  {
    path: 'lots',
    loadComponent: () => import('./pages/lots').then((m) => m.LotsPage),
    canActivate: [signedIn],
  },
  {
    path: 'lots/:id',
    loadComponent: () => import('./pages/lot').then((m) => m.LotPage),
    canActivate: [signedIn],
  },
  {
    path: 'comparison',
    loadComponent: () => import('./pages/comparison').then((m) => m.ComparisonPage),
    canActivate: [signedIn],
  },
  {
    path: 'reports',
    loadComponent: () => import('./pages/reports').then((m) => m.Reports),
    canActivate: [signedIn],
  },
  ...entityRoutes,
  { path: '**', loadComponent: () => import('./pages/not-found').then((m) => m.NotFound) },
];
