import { Component, computed, inject, signal } from '@angular/core';
import { ToastService } from '@core/services/toast';

interface NotificationItem {
  id: number;
  type: string;
  title: string;
  message: string;
  createdAt: string;
  isRead: boolean;
}

const INITIAL_NOTIFICATIONS: NotificationItem[] = [
  {
    id: 1,
    type: 'EXAM_PUBLISHED',
    title: 'Đề thi "Kiểm tra 15 phút — Hàm số bậc hai" đã được công khai',
    message: 'Đề thi hiện đã xuất hiện trong Thư viện công khai kèm mã QR tra cứu đáp án.',
    createdAt: '09/12/2026 09:15',
    isRead: false,
  },
  {
    id: 2,
    type: 'SUBMISSION_GRADED',
    title: 'Có 12 lượt làm bài mới cho bộ đề Toán 10A',
    message: 'Điểm trung bình hiện tại đạt 8.2/10. Xem chi tiết tại thống kê kho đề.',
    createdAt: '08/12/2026 16:40',
    isRead: false,
  },
  {
    id: 3,
    type: 'PDF_EXPORT',
    title: 'Xuất thành công 4 mã đề trộn (101–104) khổ A4',
    message: 'Tệp PDF đề thi và phiếu tô OMR đã sẵn sàng để tải xuống và in ấn.',
    createdAt: '07/12/2026 14:05',
    isRead: true,
  },
  {
    id: 4,
    type: 'SYSTEM',
    title: 'Cập nhật quy chuẩn danh mục Môn học & Khối lớp học kỳ I',
    message: 'Quản trị viên đã bổ sung danh mục Tin học · Đại học Năm 1 vào hệ thống.',
    createdAt: '05/12/2026 08:30',
    isRead: true,
  },
];

@Component({
  selector: 'ef-notifications-page',
  standalone: true,
  templateUrl: './notifications.html',
  styleUrl: './notifications.css',
})
export class NotificationsPage {
  private readonly toast = inject(ToastService);

  protected readonly activeTab = signal<'ALL' | 'UNREAD'>('ALL');
  protected readonly items = signal<NotificationItem[]>(INITIAL_NOTIFICATIONS);
  protected readonly unreadItems = computed(() => this.items().filter((n) => !n.isRead));
  protected readonly visibleItems = computed(() =>
    this.activeTab() === 'UNREAD' ? this.unreadItems() : this.items(),
  );

  protected markRead(id: number): void {
    this.items.update((list) =>
      list.map((item) => (item.id === id ? { ...item, isRead: true } : item)),
    );
  }

  protected markAllRead(): void {
    this.items.update((list) => list.map((item) => ({ ...item, isRead: true })));
    this.toast.show('Đã đánh dấu tất cả thông báo là đã đọc.', 'info');
  }
}
