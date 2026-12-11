import { Routes } from '@angular/router';

export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('@layouts/app-shell-layout/app-shell-layout').then((m) => m.AppShellLayout),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./pages/dashboard/dashboard').then((m) => m.AdminDashboardPage),
        data: { breadcrumb: 'Dashboard hệ thống' },
      },
      {
        path: 'users',
        loadComponent: () => import('./pages/users/users').then((m) => m.AdminUsersPage),
        data: { breadcrumb: 'Người dùng' },
      },
      {
        path: 'categories',
        loadComponent: () =>
          import('./pages/categories/categories').then((m) => m.AdminCategoriesPage),
        data: { breadcrumb: 'Môn học & Lớp/Khối' },
      },
      {
        path: 'public-exams',
        loadComponent: () =>
          import('./pages/public-exams/public-exams').then((m) => m.AdminPublicExamsPage),
        data: { breadcrumb: 'Kiểm duyệt đề công khai' },
      },
      {
        path: 'reports',
        loadComponent: () => import('./pages/reports/reports').then((m) => m.AdminReportsPage),
        data: { breadcrumb: 'Báo cáo & Vi phạm' },
      },
      {
        path: 'audit-logs',
        loadComponent: () =>
          import('./pages/audit-logs/audit-logs').then((m) => m.AdminAuditLogsPage),
        data: { breadcrumb: 'Nhật ký hệ thống' },
      },
    ],
  },
];
