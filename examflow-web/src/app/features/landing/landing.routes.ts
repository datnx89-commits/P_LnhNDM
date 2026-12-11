import { Routes } from '@angular/router';
import { PublicLayout } from '@layouts/public-layout/public-layout';
import { HomePage } from './pages/home/home';
import { LibraryCollectionDetailPage } from './pages/library-collection-detail/library-collection-detail';
import { LibraryExamDetailPage } from './pages/library-exam-detail/library-exam-detail';
import { LibraryPage } from './pages/library/library';

export const LANDING_ROUTES: Routes = [
  {
    path: '',
    component: PublicLayout,
    children: [
      {
        path: '',
        component: HomePage,
        title: 'ExamFlow — Nền tảng Tạo Đề Thi & Ôn Luyện Trực Tuyến',
      },
      { path: 'library', component: LibraryPage, title: 'Thư viện đề công khai — ExamFlow' },
      {
        path: 'library/exams/:id',
        component: LibraryExamDetailPage,
        title: 'Chi tiết đề công khai — ExamFlow',
      },
      {
        path: 'library/collections/:id',
        component: LibraryCollectionDetailPage,
        title: 'Chi tiết Bộ đề công khai — ExamFlow',
      },
    ],
  },
];
