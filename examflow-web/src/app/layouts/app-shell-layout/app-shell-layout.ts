import { HttpClient } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  ActivatedRoute,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter, finalize, map, startWith } from 'rxjs';
import { UserRole } from '@core/models/session.model';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { environment } from '@env/environment';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';

@Component({
  selector: 'ef-app-shell-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, EfIcon],
  templateUrl: './app-shell-layout.html',
  styleUrl: './app-shell-layout.css',
})
export class AppShellLayout {
  protected readonly session = inject(SessionService);
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  protected readonly mobileSidebarOpen = signal(false);
  protected readonly userMenuOpen = signal(false);

  private readonly navState = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      startWith(null),
      map(() => {
        let current: ActivatedRoute | null = this.route;
        while (current?.firstChild) {
          current = current.firstChild;
        }
        return {
          url: this.router.url.toLowerCase(),
          data: current?.snapshot?.data ?? {},
        };
      }),
    ),
    { initialValue: { url: this.router.url.toLowerCase(), data: {} as Record<string, unknown> } },
  );

  protected readonly activeRole = computed<Exclude<UserRole, 'GUEST'>>(() => {
    const url = this.navState().url;
    if (url.startsWith('/student')) return 'STUDENT';
    if (url.startsWith('/admin')) return 'ADMIN';
    if (url.startsWith('/lecturer')) return 'LECTURER';
    const sessionRole = this.session.role();
    return sessionRole === 'GUEST' ? 'LECTURER' : sessionRole;
  });

  protected readonly roleLabel = computed(() => {
    switch (this.activeRole()) {
      case 'STUDENT':
        return 'Sinh viên';
      case 'ADMIN':
        return 'Quản trị viên';
      default:
        return 'Giảng viên';
    }
  });

  protected readonly roleBadgeClass = computed(() => {
    switch (this.activeRole()) {
      case 'STUDENT':
        return 'badge-emerald';
      case 'ADMIN':
        return 'badge-ink';
      default:
        return 'badge-sky';
    }
  });

  protected readonly breadcrumb = computed(() => {
    const data = this.navState().data;
    return (data['breadcrumb'] as string) || (data['title'] as string) || 'Tổng quan';
  });

  protected toggleSidebar(): void {
    this.mobileSidebarOpen.update((v) => !v);
  }

  protected closeSidebar(): void {
    this.mobileSidebarOpen.set(false);
  }

  protected toggleUserMenu(): void {
    this.userMenuOpen.update((v) => !v);
  }

  protected logout(): void {
    this.userMenuOpen.set(false);
    this.http
      .post(`${environment.apiBaseUrl}/auth/logout`, {}, { withCredentials: true })
      .pipe(finalize(() => this.finishLogout()))
      .subscribe({ error: () => undefined });
  }

  private finishLogout(): void {
    this.session.logout();
    this.toast.show('Đã đăng xuất khỏi ExamFlow.', 'info');
    this.router.navigateByUrl('/auth/login');
  }
}
