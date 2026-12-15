import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import { TrashItemDto } from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-trash',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './trash.html',
  styleUrl: './trash.css',
})
export class LecturerTrashPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly items = signal<TrashItemDto[]>([]);
  protected readonly pendingDelete = signal<TrashItemDto | null>(null);
  protected readonly showEmptyTrashModal = signal(false);

  ngOnInit(): void {
    this.loadTrash();
  }

  protected typeLabel(type: TrashItemDto['itemType']): string {
    if (type === 'FOLDER') return 'Thư mục';
    if (type === 'COLLECTION') return 'Bộ đề';
    return 'Bài kiểm tra';
  }

  protected restoreAll(): void {
    this.api
      .restoreAllTrash()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.loadTrash();
          this.toast.show(`Đã khôi phục tất cả (${res.affectedCount} mục) về Kho tài liệu.`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể khôi phục tất cả mục.'), 'danger');
        },
      });
  }

  protected confirmEmptyTrash(): void {
    this.api
      .emptyTrash()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.showEmptyTrashModal.set(false);
          this.loadTrash();
          this.toast.show(`Đã dọn sạch thùng rác (${res.affectedCount} mục đã xóa vĩnh viễn).`, 'info');
        },
        error: (err: HttpErrorResponse) => {
          this.showEmptyTrashModal.set(false);
          this.toast.show(extractApiError(err, 'Không thể dọn sạch thùng rác.'), 'danger');
        },
      });
  }

  protected restoreItem(item: TrashItemDto): void {
    this.api
      .restoreTrashItem(item.itemType, item.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.loadTrash();
          this.toast.show(`Đã khôi phục "${item.name}" về Kho tài liệu.`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể khôi phục mục này.'), 'danger');
        },
      });
  }

  protected confirmPermanentDelete(): void {
    const target = this.pendingDelete();
    if (!target) return;

    this.api
      .permanentDeleteTrashItem(target.itemType, target.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.pendingDelete.set(null);
          this.loadTrash();
          this.toast.show(`Đã xóa vĩnh viễn "${target.name}".`, 'info');
        },
        error: (err: HttpErrorResponse) => {
          this.pendingDelete.set(null);
          this.toast.show(extractApiError(err, 'Không thể xóa vĩnh viễn mục này.'), 'danger');
        },
      });
  }

  private loadTrash(): void {
    this.api
      .getTrash('ALL')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (list) => this.items.set(list) });
  }
}
