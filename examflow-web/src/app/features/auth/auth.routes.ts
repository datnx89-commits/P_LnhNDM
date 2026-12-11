import { Routes } from '@angular/router';
import { PublicLayout } from '@layouts/public-layout/public-layout';
import { ForbiddenPage } from './pages/forbidden/forbidden';
import { ForgotPasswordPage } from './pages/forgot-password/forgot-password';
import { LoginPage } from './pages/login/login';
import { RegisterPage } from './pages/register/register';
import { ResetPasswordPage } from './pages/reset-password/reset-password';
import { SelectRolePage } from './pages/select-role/select-role';
import { VerifyEmailPage } from './pages/verify-email/verify-email';

export const AUTH_ROUTES: Routes = [
  {
    path: '',
    component: PublicLayout,
    children: [
      { path: '', redirectTo: 'login', pathMatch: 'full' },
      {
        path: 'login',
        component: LoginPage,
        title: 'Đăng nhập — ExamFlow',
        data: { noFrame: true },
      },
      {
        path: 'register',
        component: RegisterPage,
        title: 'Đăng ký tài khoản — ExamFlow',
        data: { noFrame: true },
      },
      {
        path: 'forgot-password',
        component: ForgotPasswordPage,
        title: 'Quên mật khẩu — ExamFlow',
        data: { noFrame: true },
      },
      {
        path: 'reset-password',
        component: ResetPasswordPage,
        title: 'Đặt lại mật khẩu mới — ExamFlow',
        data: { noFrame: true },
      },
      {
        path: 'verify-email',
        component: VerifyEmailPage,
        title: 'Xác thực Email — ExamFlow',
        data: { noFrame: true },
      },
      {
        path: 'select-role',
        component: SelectRolePage,
        title: 'Chọn vai trò — ExamFlow',
        data: { noFrame: true },
      },
      {
        path: 'forbidden',
        component: ForbiddenPage,
        title: 'Không có quyền truy cập — ExamFlow',
        data: { noFrame: true },
      },
    ],
  },
];
