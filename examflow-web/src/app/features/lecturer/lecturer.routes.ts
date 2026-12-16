import { Routes } from '@angular/router';

export const LECTURER_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('@layouts/app-shell-layout/app-shell-layout').then((m) => m.AppShellLayout),
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      {
        path: 'dashboard',
        data: { breadcrumb: 'Tổng quan' },
        loadComponent: () =>
          import('./pages/dashboard/dashboard').then((m) => m.LecturerDashboardPage),
      },
      {
        path: 'repository',
        data: { breadcrumb: 'Kho tài liệu' },
        loadComponent: () =>
          import('./pages/repository/repository').then((m) => m.LecturerRepositoryPage),
      },
      {
        path: 'exams/new',
        data: { breadcrumb: 'Soạn thảo bài kiểm tra mới' },
        loadComponent: () =>
          import('./pages/exam-editor/exam-editor').then((m) => m.LecturerExamEditorPage),
      },
      {
        path: 'exams/:id/edit',
        data: { breadcrumb: 'Chỉnh sửa đề kiểm tra' },
        loadComponent: () =>
          import('./pages/exam-editor/exam-editor').then((m) => m.LecturerExamEditorPage),
      },
      {
        path: 'exams/:id/questions',
        data: { breadcrumb: 'Biên tập câu hỏi' },
        loadComponent: () =>
          import('./pages/question-studio/question-studio').then((m) => m.LecturerQuestionStudioPage),
      },
      {
        path: 'exams/:id/publish',
        data: { breadcrumb: 'Trộn mã đề & Xuất bản' },
        loadComponent: () =>
          import('./pages/publish-center/publish-center').then((m) => m.LecturerPublishCenterPage),
      },
      {
        path: 'share-links',
        data: { breadcrumb: 'Quản lý Link & QR' },
        loadComponent: () =>
          import('./pages/share-links/share-links').then((m) => m.LecturerShareLinksPage),
      },
      {
        path: 'exams/:id',
        data: { breadcrumb: 'Chi tiết bài kiểm tra' },
        loadComponent: () =>
          import('./pages/exam-detail/exam-detail').then((m) => m.LecturerExamDetailPage),
      },
      {
        path: 'collections',
        data: { breadcrumb: 'Bộ đề ôn tập' },
        loadComponent: () =>
          import('./pages/collections/collections').then((m) => m.LecturerCollectionsPage),
      },
      {
        path: 'collections/:id',
        data: { breadcrumb: 'Chi tiết Bộ đề' },
        loadComponent: () =>
          import('./pages/collection-detail/collection-detail').then(
            (m) => m.LecturerCollectionDetailPage,
          ),
      },
      {
        path: 'print-settings',
        data: { breadcrumb: 'Mẫu đầu đề & Bố cục' },
        loadComponent: () =>
          import('./pages/print-settings/print-settings').then((m) => m.LecturerPrintSettingsPage),
      },
      {
        path: 'answer-sheets',
        data: { breadcrumb: 'Phiếu tô đáp án (OMR)' },
        loadComponent: () =>
          import('./pages/answer-sheets/answer-sheets').then((m) => m.LecturerAnswerSheetsPage),
      },
      {
        path: 'syntax-guide',
        data: { breadcrumb: 'Hướng dẫn cú pháp' },
        loadComponent: () =>
          import('./pages/syntax-guide/syntax-guide').then((m) => m.LecturerSyntaxGuidePage),
      },
      {
        path: 'public-stats',
        data: { breadcrumb: 'Thống kê công khai' },
        loadComponent: () =>
          import('./pages/public-stats/public-stats').then((m) => m.LecturerPublicStatsPage),
      },
      {
        path: 'error-reports',
        data: { breadcrumb: 'Báo cáo lỗi đề' },
        loadComponent: () =>
          import('./pages/error-reports/error-reports').then((m) => m.LecturerErrorReportsPage),
      },
      {
        path: 'trash',
        data: { breadcrumb: 'Thùng rác' },
        loadComponent: () => import('./pages/trash/trash').then((m) => m.LecturerTrashPage),
      },
    ],
  },
];
