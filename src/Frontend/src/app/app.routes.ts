import { Routes } from '@angular/router';
import { adminGuard, reviewerGuard, signedInGuard } from './guards/auth.guards';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./pages/login-page').then((m) => m.LoginPage) },
  {
    path: '',
    canActivate: [signedInGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'documents' },
      {
        path: 'documents',
        loadComponent: () => import('./pages/documents-page').then((m) => m.DocumentsPage),
      },
      {
        path: 'documents/:id',
        loadComponent: () =>
          import('./pages/document-detail-page').then((m) => m.DocumentDetailPage),
      },
      {
        path: 'review',
        canActivate: [reviewerGuard],
        loadComponent: () => import('./pages/review-page').then((m) => m.ReviewPage),
      },
      {
        path: 'categories',
        canActivate: [adminGuard],
        loadComponent: () => import('./pages/categories-page').then((m) => m.CategoriesPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
