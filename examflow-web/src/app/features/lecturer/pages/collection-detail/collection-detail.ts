import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import { ExamCollectionDetail, LecturerExamSummary } from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-collection-detail',
  standalone: true,
  imports: [RouterLink, EfIcon],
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
  protected readonly confirmRemoveExamTarget = signal<LecturerExamSummary | null>(null);
  protected readonly selectedToAdd = signal<Set<number>>(new Set());

  protected readonly collectionExams = computed(() => this.collection()?.exams ?? []);

  ngOnInit(): void {
    if (!this.collectionId) return;
    this.loadDetail();
    this.api
      .getExams({ visibility: 'PUBLIC', page: 1, pageSize: 100 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (res) => this.publicExams.set(res.items) });
  }

  protected copyShareLink(): void {
    if (!this.collectionId) return;
    this.api
      .shareCollection(this.collectionId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          const url = `${window.location.origin}/share/${res.shareSlug}`;
          navigator.clipboard?.writeText(url).catch(() => undefined);
          this.toast.show(`Đã sao chép link chia sẻ: ${url}`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể tạo link chia sẻ.'), 'danger');
        },
      });
  }

  protected openAddModal(): void {
    this.selectedToAdd.set(new Set(this.collectionExams().map((e) => e.id)));
    this.showAddModal.set(true);
  }

  protected toggleSelect(id: number): void {
    this.selectedToAdd.update((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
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
    if (!exam) return;

    this.confirmRemoveExamTarget.set(null);
    const remaining = this.collectionExams()
      .map((e) => e.id)
      .filter((x) => x !== exam.id);
    this.saveExamIds(remaining, `Đã gỡ "${exam.title}" khỏi bộ đề.`);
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
