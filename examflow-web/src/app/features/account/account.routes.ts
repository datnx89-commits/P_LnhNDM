import { Routes } from '@angular/router';
import { AppShellLayout } from '@layouts/app-shell-layout/app-shell-layout';
import { NotificationsPage } from './pages/notifications/notifications';
import { ProfilePage } from './pages/profile/profile';

export const ACCOUNT_ROUTES: Routes = [
  {
    path: '',
    component: AppShellLayout,
    children: [
      { path: '', redirectTo: 'profile', pathMatch: 'full' },
      {
        path: 'profile',
        component: ProfilePage,
        title: 'Hồ sơ cá nhân & Bảo mật — ExamFlow',
        data: { breadcrumb: 'Hồ sơ cá nhân' },
      },
      {
        path: 'notifications',
        component: NotificationsPage,
        title: 'Trung tâm thông báo — ExamFlow',
        data: { breadcrumb: 'Thông báo' },
      },
    ],
  },
];
