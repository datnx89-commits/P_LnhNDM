import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadChildren: () => import('@features/landing/landing.routes').then((m) => m.LANDING_ROUTES),
  },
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
    loadChildren: () => import('@features/account/account.routes').then((m) => m.ACCOUNT_ROUTES),
  },
  {
    path: 'lecturer',
    loadChildren: () => import('@features/lecturer/lecturer.routes').then((m) => m.LECTURER_ROUTES),
  },
  {
    path: 'student',
    loadChildren: () => import('@features/student/student.routes').then((m) => m.STUDENT_ROUTES),
  },
  {
    path: 'admin',
    loadChildren: () => import('@features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
  },
  { path: '**', redirectTo: '' },
];
