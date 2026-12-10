import { Routes } from '@angular/router';
import { PublicLayout } from '@layouts/public-layout/public-layout';
import { SharePage } from './pages/share-page/share-page';

export const SHARE_ROUTES: Routes = [
  {
    path: '',
    component: PublicLayout,
    children: [
      { path: '', component: SharePage, title: 'Liên kết & Mã QR chia sẻ — ExamFlow' },
      { path: ':slug', component: SharePage, title: 'Liên kết & Mã QR chia sẻ — ExamFlow' },
    ],
  },
];
