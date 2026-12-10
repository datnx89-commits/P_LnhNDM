import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { MOCK_TRASH_ITEMS, TrashItem } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-trash',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './trash.html',
  styleUrl: './trash.css',
})
export class LecturerTrashPage {
  private readonly toast = inject(ToastService);

  protected readonly items = signal<TrashItem[]>([...MOCK_TRASH_ITEMS]);
  protected readonly pendingDelete = signal<TrashItem | null>(null);

  protected restoreItem(item: TrashItem): void {
    this.items.update((list) => list.filter((x) => x.id !== item.id));
    this.toast.show(`Đã khôi phục "${item.name}" về Kho tài liệu.`, 'success');
  }

  protected confirmPermanentDelete(): void {
    const target = this.pendingDelete();
    if (!target) return;
    this.items.update((list) => list.filter((x) => x.id !== target.id));
    this.pendingDelete.set(null);
    this.toast.show(`Đã xóa vĩnh viễn "${target.name}".`, 'info');
  }
}
