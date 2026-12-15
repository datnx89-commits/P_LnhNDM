import { Routes } from '@angular/router';
import { authGuard } from '@core/guards/auth-guard';
import { roleGuard } from '@core/guards/role-guard';

export const routes: Routes = [
  {
    path: 'auth',
    loadChildren: () => import('@features/auth/auth.routes').then((m) => m.AUTH_ROUTES),
  },
  {
    path: 'share',
    loadChildren: () => import('@features/share/share.routes').then((m) => m.SHARE_ROUTES),
  },
  {
    path: 'account',
    canActivate: [authGuard],
    loadChildren: () => import('@features/account/account.routes').then((m) => m.ACCOUNT_ROUTES),
  },
  {
    path: 'lecturer',
    canActivate: [authGuard, roleGuard(['LECTURER'])],
    loadChildren: () => import('@features/lecturer/lecturer.routes').then((m) => m.LECTURER_ROUTES),
  },
  {
    path: 'student',
    canActivate: [authGuard, roleGuard(['STUDENT'])],
    loadChildren: () => import('@features/student/student.routes').then((m) => m.STUDENT_ROUTES),
  },
  {
    path: 'admin',
    canActivate: [authGuard, roleGuard(['ADMIN'])],
    loadChildren: () => import('@features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
  },
  {
    path: '',
    loadChildren: () => import('@features/landing/landing.routes').then((m) => m.LANDING_ROUTES),
  },
  { path: '**', redirectTo: '' },
];
