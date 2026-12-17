import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { environment } from '@env/environment';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import {
  ExamCollectionDetail,
  LecturerExamDetail,
  LecturerExamSummary,
} from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-collection-detail',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './collection-detail.html',
  styleUrl: './collection-detail.css',
})
export class LecturerCollectionDetailPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly collectionId = Number(this.route.snapshot.paramMap.get('id'));

  protected readonly collection = signal<ExamCollectionDetail | null>(null);
  protected readonly publicExams = signal<LecturerExamSummary[]>([]);
  protected readonly showAddModal = signal(false);
  protected readonly addSearchQuery = signal('');
  protected readonly previewExam = signal<LecturerExamDetail | null>(null);
  protected readonly previewLoading = signal(false);
  protected readonly confirmRemoveExamTarget = signal<LecturerExamSummary | null>(null);
  protected readonly selectedToAdd = signal<Set<number>>(new Set());
  protected readonly shareModalUrl = signal<string | null>(null);
  protected readonly shareQrImageUrl = signal<string | null>(null);

  protected readonly collectionExams = computed(() => this.collection()?.exams ?? []);

  protected readonly filteredPublicExams = computed(() => {
    const q = this.addSearchQuery().trim().toLowerCase();
    const list = this.publicExams();
    if (!q) return list;
    return list.filter((e) =>
      `${e.title} ${e.subjectName} ${e.gradeLevelName} ${e.folderPath}`.toLowerCase().includes(q),
    );
  });

  ngOnInit(): void {
    if (!this.collectionId) return;
    this.loadDetail();
    this.api
      .getExams({ visibility: 'PUBLIC', page: 1, pageSize: 100 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (res) => this.publicExams.set(res.items) });
  }

  protected toggleCollectionVisibility(): void {
    const col = this.collection();
    if (!col) return;
    const nextVisibility = col.visibility === 'PUBLIC' ? 'PRIVATE' : 'PUBLIC';
    this.api
      .updateCollection(col.id, {
        title: col.title,
        description: col.description,
        subjectId: col.subjectId,
        gradeLevelId: col.gradeLevelId,
        visibility: nextVisibility,
        examIds: col.exams.map((e) => e.id),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.collection.set(updated);
          this.toast.show(
            nextVisibility === 'PUBLIC' ? 'Đã công khai bộ đề.' : 'Đã chuyển bộ đề sang Riêng tư.',
            'success',
          );
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể đổi trạng thái bộ đề.'), 'danger');
        },
      });
  }

  protected openShareQrModal(): void {
    const col = this.collection();
    if (!this.collectionId || !col) return;
    if (col.visibility !== 'PUBLIC') {
      this.toast.show('Chỉ Bộ đề ở trạng thái Công khai mới có thể tạo Link & mã QR quét nhanh.', 'warning');
      return;
    }

    this.api
      .shareCollection(this.collectionId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          const url = `${window.location.origin}/share/${res.shareSlug}`;
          const qrUrl = `${environment.apiBaseUrl}/share/${encodeURIComponent(res.shareSlug)}/qr-png?origin=${encodeURIComponent(window.location.origin)}`;
          this.shareModalUrl.set(url);
          this.shareQrImageUrl.set(qrUrl);
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể tạo link & mã QR chia sẻ.'), 'danger');
        },
      });
  }

  protected copyShareModalUrl(): void {
    const url = this.shareModalUrl();
    if (!url) return;
    navigator.clipboard?.writeText(url).catch(() => undefined);
    this.toast.show('Đã sao chép link chia sẻ bộ đề.', 'success');
  }

  protected closeShareQrModal(): void {
    this.shareModalUrl.set(null);
    this.shareQrImageUrl.set(null);
  }

  protected openAddModal(): void {
    this.selectedToAdd.set(new Set(this.collectionExams().map((e) => e.id)));
    this.addSearchQuery.set('');
    this.previewExam.set(null);
    this.previewLoading.set(false);
    this.showAddModal.set(true);
  }

  protected openPreview(exam: LecturerExamSummary): void {
    this.previewLoading.set(true);
    this.previewExam.set(null);
    this.api
      .getExamDetail(exam.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.previewExam.set(detail);
          this.previewLoading.set(false);
        },
        error: (err: HttpErrorResponse) => {
          this.previewLoading.set(false);
          this.toast.show(extractApiError(err, 'Không tải được chi tiết bài kiểm tra.'), 'danger');
        },
      });
  }

  protected closePreview(): void {
    this.previewExam.set(null);
    this.previewLoading.set(false);
  }

  protected toggleSelect(id: number): void {
    this.selectedToAdd.update((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  protected isInCollection(examId: number): boolean {
    return this.collectionExams().some((e) => e.id === examId);
  }

  protected quickAddExam(exam: LecturerExamSummary): void {
    const col = this.collection();
    if (!col) return;

    this.api
      .addExamToCollection(col.id, exam.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.collection.set(updated);
          this.selectedToAdd.update((prev) => {
            const next = new Set(prev);
            next.add(exam.id);
            return next;
          });
          this.toast.show(`Đã thêm nhanh "${exam.title}" vào bộ đề.`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể thêm bài kiểm tra vào bộ đề.'), 'danger');
        },
      });
  }

  protected confirmAddExams(): void {
    this.saveExamIds(Array.from(this.selectedToAdd()), 'Đã cập nhật danh sách đề trong bộ.');
    this.showAddModal.set(false);
  }

  protected requestRemoveExam(exam: LecturerExamSummary): void {
    this.confirmRemoveExamTarget.set(exam);
  }

  protected confirmRemoveExam(): void {
    const exam = this.confirmRemoveExamTarget();
    const col = this.collection();
    if (!exam || !col) return;

    this.confirmRemoveExamTarget.set(null);
    this.api
      .removeExamFromCollection(col.id, exam.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.collection.set(updated);
          this.toast.show(`Đã gỡ "${exam.title}" khỏi bộ đề.`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể gỡ bài kiểm tra khỏi bộ đề.'), 'danger');
        },
      });
  }

  private saveExamIds(examIds: number[], successMessage: string): void {
    const col = this.collection();
    if (!col) return;

    this.api
      .updateCollection(col.id, {
        title: col.title,
        description: col.description,
        subjectId: col.subjectId,
        gradeLevelId: col.gradeLevelId,
        visibility: col.visibility,
        examIds,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.collection.set(updated);
          this.toast.show(successMessage, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể cập nhật bộ đề.'), 'danger');
        },
      });
  }

  private loadDetail(): void {
    this.api
      .getCollectionDetail(this.collectionId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (detail) => this.collection.set(detail) });
  }
}
