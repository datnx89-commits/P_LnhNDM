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
  protected readonly detailNotification = signal<NotificationItem | null>(null);
  protected readonly unreadItems = computed(() => this.items().filter((n) => !n.isRead));
  protected readonly readItems = computed(() => this.items().filter((n) => n.isRead));
  protected readonly visibleItems = computed(() =>
    this.activeTab() === 'UNREAD' ? this.unreadItems() : this.items(),
  );

  ngOnInit(): void {
    this.loadNotifications();
  }

  protected typeLabel(type: string): string {
    switch (type) {
      case 'EXAM_ERROR_REPORTED':
        return 'Báo cáo lỗi đề';
      case 'EXAM_ERROR_RESOLVED':
        return 'Phản hồi lỗi đề';
      case 'EXAM_MODERATION':
        return 'Kiểm duyệt đề';
      default:
        return 'Hệ thống';
    }
  }

  protected openDetail(id: number): void {
    this.accountApi
      .getNotificationById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          const formatted = {
            ...detail,
            createdAt: this.formatDateTime(detail.createdAt),
            readAt: detail.readAt ? this.formatDateTime(detail.readAt) : null,
          };
          this.detailNotification.set(formatted);
          this.items.update((list) =>
            list.map((item) => (item.id === id ? { ...item, isRead: true, readAt: formatted.readAt } : item)),
          );
          this.syncUnreadCount();
        },
        error: () => {
          this.toast.show('Không thể tải chi tiết thông báo.', 'danger');
        },
      });
  }

  protected closeDetail(): void {
    this.detailNotification.set(null);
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
          this.syncUnreadCount();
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
          this.syncUnreadCount();
          this.toast.show('Đã đánh dấu tất cả thông báo là đã đọc.', 'info');
        },
        error: () => {
          this.toast.show('Không thể đánh dấu tất cả là đã đọc.', 'danger');
        },
      });
  }

  protected deleteOne(id: number): void {
    this.accountApi
      .deleteNotification(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.items.update((list) => list.filter((item) => item.id !== id));
          if (this.detailNotification()?.id === id) {
            this.detailNotification.set(null);
          }
          this.syncUnreadCount();
          this.toast.show('Đã xóa thông báo.', 'info');
        },
        error: () => {
          this.toast.show('Không thể xóa thông báo.', 'danger');
        },
      });
  }

  protected deleteAllRead(): void {
    this.accountApi
      .deleteReadNotifications()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.items.update((list) => list.filter((item) => !item.isRead));
          this.syncUnreadCount();
          this.toast.show(`Đã xóa ${res.deletedCount} thông báo đã đọc.`, 'info');
        },
        error: () => {
          this.toast.show('Không thể xóa thông báo đã đọc.', 'danger');
        },
      });
  }

  private syncUnreadCount(): void {
    this.session.setUnreadNotificationCount(this.unreadItems().length);
    window.dispatchEvent(new Event('ef:notifications-changed'));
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
