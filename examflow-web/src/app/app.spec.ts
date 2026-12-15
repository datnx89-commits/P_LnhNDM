import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { App } from './app';
import { routes } from './app.routes';
import { PublicLibraryApiService } from './features/landing/services/public-library-api';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter(routes),
        { provide: PublicLibraryApiService, useValue: { getExams: () => of({ items: [] }) } },
      ],
    }).compileComponents();
  });

  it('should create the app and render HomePage at /', async () => {
    const fixture = TestBed.createComponent(App);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Tạo đề thông minh, ôn luyện tức thì.');
    expect(text).toContain('Bắt đầu với ExamFlow');
    expect(fixture.nativeElement.querySelector('svg')).toBeTruthy();
  });

  it('should render LoginPage at /auth/login', async () => {
    const fixture = TestBed.createComponent(App);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/auth/login');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Đăng nhập tài khoản');
  });
});
