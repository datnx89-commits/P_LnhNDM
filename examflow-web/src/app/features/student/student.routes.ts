import { Routes } from '@angular/router';

export const STUDENT_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('@layouts/app-shell-layout/app-shell-layout').then((m) => m.AppShellLayout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'library',
      },
      {
        path: 'dashboard',
        data: { breadcrumb: 'Tổng quan cá nhân' },
        loadComponent: () =>
          import('./pages/dashboard/dashboard').then((m) => m.StudentDashboardPage),
      },
      {
        path: 'library',
        data: { breadcrumb: 'Thư viện đề ôn tập' },
        loadComponent: () => import('./pages/library/library').then((m) => m.StudentLibraryPage),
      },
      {
        path: 'exams/:id',
        data: { breadcrumb: 'Chi tiết đề ôn tập' },
        loadComponent: () =>
          import('./pages/exam-detail/exam-detail').then((m) => m.StudentExamDetailPage),
      },
      {
        path: 'collections/:id',
        data: { breadcrumb: 'Chi tiết Bộ đề' },
        loadComponent: () =>
          import('./pages/collection-detail/collection-detail').then(
            (m) => m.StudentCollectionDetailPage,
          ),
      },
      {
        path: 'exams/:id/take',
        data: { breadcrumb: 'Làm bài trực tuyến' },
        loadComponent: () =>
          import('./pages/take-exam/take-exam').then((m) => m.StudentTakeExamPage),
      },
      {
        path: 'attempts/:id',
        data: { breadcrumb: 'Kết quả làm bài' },
        loadComponent: () =>
          import('./pages/attempt-result/attempt-result').then((m) => m.StudentAttemptResultPage),
      },
      {
        path: 'offline-check',
        data: { breadcrumb: 'Đối chiếu đáp án Offline' },
        loadComponent: () =>
          import('./pages/offline-check/offline-check').then((m) => m.StudentOfflineCheckPage),
      },
      {
        path: 'history',
        data: { breadcrumb: 'Lịch sử làm bài' },
        loadComponent: () => import('./pages/history/history').then((m) => m.StudentHistoryPage),
      },
      {
        path: 'bookmarks',
        data: { breadcrumb: 'Đề yêu thích đã lưu' },
        loadComponent: () =>
          import('./pages/bookmarks/bookmarks').then((m) => m.StudentBookmarksPage),
      },
      {
        path: 'statistics',
        data: { breadcrumb: 'Thống kê ôn tập' },
        loadComponent: () =>
          import('./pages/statistics/statistics').then((m) => m.StudentStatisticsPage),
      },
      {
        path: 'reports',
        data: { breadcrumb: 'Báo cáo lỗi đã gửi' },
        loadComponent: () => import('./pages/reports/reports').then((m) => m.StudentReportsPage),
      },
    ],
  },
];
