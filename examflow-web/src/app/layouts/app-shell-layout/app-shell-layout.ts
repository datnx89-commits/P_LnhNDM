import { HttpClient } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  ActivatedRoute,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter, finalize, fromEvent, map, merge, startWith } from 'rxjs';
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
export class AppShellLayout implements OnInit {
  protected readonly session = inject(SessionService);
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly mobileSidebarOpen = signal(false);
  protected readonly userMenuOpen = signal(false);
  protected readonly pendingReportCount = signal(0);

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

  // Tách 2 không gian riêng cho Giảng viên: Quản lý Kho (TV3) và Soạn đề & In ấn (TV2).
  protected readonly lecturerSpace = computed<'warehouse' | 'authoring'>(() => {
    const url = this.navState().url;
    if (
      url.startsWith('/lecturer/exams/new')
      || /\/lecturer\/exams\/\d+\/(edit|questions|publish)/.test(url)
      || url.startsWith('/lecturer/print-settings')
      || url.startsWith('/lecturer/answer-sheets')
      || url.startsWith('/lecturer/syntax-guide')
      || url.startsWith('/lecturer/share-links')
    ) {
      return 'authoring';
    }
    return 'warehouse';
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

  ngOnInit(): void {
    merge(
      this.router.events.pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd)),
      fromEvent(window, 'ef:reports-changed'),
    )
      .pipe(startWith(null), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refreshPendingReports());

    merge(
      this.router.events.pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd)),
      fromEvent(window, 'ef:notifications-changed'),
    )
      .pipe(startWith(null), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.refreshUnreadNotifications());
  }

  private refreshUnreadNotifications(): void {
    if (!this.session.isLoggedIn()) {
      this.session.setUnreadNotificationCount(0);
      return;
    }
    this.http
      .get<{ unreadCount: number }>(`${environment.apiBaseUrl}/me/notifications/unread-count`)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => this.session.setUnreadNotificationCount(res.unreadCount ?? 0),
        error: () => undefined,
      });
  }

  private refreshPendingReports(): void {
    if (this.session.role() !== 'LECTURER') {
      this.pendingReportCount.set(0);
      return;
    }
    this.http
      .get<unknown[]>(`${environment.apiBaseUrl}/lecturer/error-reports?status=PENDING`)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => this.pendingReportCount.set(list.length),
        error: () => undefined,
      });
  }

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
