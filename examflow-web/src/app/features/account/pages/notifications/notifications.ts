import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { NotificationItem } from '../../models/account.model';
import { AccountApiService } from '../../services/account-api';

@Component({
  selector: 'ef-notifications-page',
  standalone: true,
  templateUrl: './notifications.html',
  styleUrl: './notifications.css',
})
export class NotificationsPage implements OnInit {
  private readonly accountApi = inject(AccountApiService);
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly activeTab = signal<'ALL' | 'UNREAD'>('ALL');
  protected readonly loading = signal(false);
  protected readonly items = signal<NotificationItem[]>([]);
  protected readonly unreadItems = computed(() => this.items().filter((n) => !n.isRead));
  protected readonly visibleItems = computed(() =>
    this.activeTab() === 'UNREAD' ? this.unreadItems() : this.items(),
  );

  ngOnInit(): void {
    this.loadNotifications();
  }

  protected markRead(id: number): void {
    this.accountApi
      .markNotificationRead(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.items.update((list) =>
            list.map((item) => (item.id === id ? { ...item, isRead: true } : item)),
          );
          this.session.setUnreadNotificationCount(this.unreadItems().length);
        },
        error: () => {
          this.toast.show('Không thể cập nhật trạng thái thông báo.', 'danger');
        },
      });
  }

  protected markAllRead(): void {
    this.accountApi
      .markAllNotificationsRead()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.items.update((list) => list.map((item) => ({ ...item, isRead: true })));
          this.session.setUnreadNotificationCount(0);
          this.toast.show('Đã đánh dấu tất cả thông báo là đã đọc.', 'info');
        },
        error: () => {
          this.toast.show('Không thể đánh dấu tất cả là đã đọc.', 'danger');
        },
      });
  }

  private loadNotifications(): void {
    this.loading.set(true);
    this.accountApi
      .getNotifications(undefined, 1, 50)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          this.items.set(
            res.items.map((n) => ({
              ...n,
              createdAt: this.formatDateTime(n.createdAt),
            })),
          );
          this.session.setUnreadNotificationCount(res.meta?.unreadCount ?? this.unreadItems().length);
        },
        error: () => {
          this.loading.set(false);
        },
      });
  }

  private formatDateTime(iso: string): string {
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('vi-VN');
  }
}
