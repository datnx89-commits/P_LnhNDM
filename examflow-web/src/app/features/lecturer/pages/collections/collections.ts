import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CatalogService, GradeLevelOption, SubjectOption } from '@core/services/catalog';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import { ExamCollectionSummary, VisibilityMode } from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-collections',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './collections.html',
  styleUrl: './collections.css',
})
export class LecturerCollectionsPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly catalogService = inject(CatalogService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly collections = signal<ExamCollectionSummary[]>([]);
  protected readonly subjects = signal<SubjectOption[]>([]);
  protected readonly gradeLevels = signal<GradeLevelOption[]>([]);

  protected readonly search = signal('');
  protected readonly subjectFilter = signal('');
  protected readonly visibilityFilter = signal<'' | VisibilityMode>('');

  protected readonly showCreateModal = signal(false);
  protected readonly confirmDeleteTarget = signal<ExamCollectionSummary | null>(null);
  protected readonly newTitle = signal('');
  protected readonly newDescription = signal('');
  protected readonly newSubjectId = signal('');
  protected readonly newGradeId = signal('');

  protected readonly filteredCollections = computed(() => {
    const q = this.search().trim().toLowerCase();
    const subj = this.subjectFilter();
    const vis = this.visibilityFilter();
    return this.collections().filter((c) => {
      if (subj && c.subjectName !== subj) return false;
      if (vis && c.visibility !== vis) return false;
      if (q && !`${c.title} ${c.description ?? ''}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  ngOnInit(): void {
    this.loadCollections();
    this.catalogService
      .getMetadata()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (meta) => {
          this.subjects.set(meta.subjects);
          this.gradeLevels.set(meta.gradeLevels);
        },
      });
  }

  protected openCreateModal(): void {
    this.newTitle.set('');
    this.newDescription.set('');
    this.newSubjectId.set(this.subjects()[0]?.id ? String(this.subjects()[0].id) : '');
    this.newGradeId.set(this.gradeLevels()[0]?.id ? String(this.gradeLevels()[0].id) : '');
    this.showCreateModal.set(true);
  }

  protected createCollection(): void {
    const title = this.newTitle().trim();
    if (title.length < 2) {
      this.toast.show('Tên bộ đề cần có tối thiểu 2 ký tự.', 'warning');
      return;
    }

    this.api
      .createCollection({
        title,
        description: this.newDescription().trim() || null,
        subjectId: this.newSubjectId() ? Number(this.newSubjectId()) : null,
        gradeLevelId: this.newGradeId() ? Number(this.newGradeId()) : null,
        visibility: 'PRIVATE',
        examIds: [],
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.showCreateModal.set(false);
          this.loadCollections();
          this.toast.show('Đã tạo bộ đề ôn tập.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể tạo bộ đề.'), 'danger');
        },
      });
  }

  protected deleteCollection(col: ExamCollectionSummary): void {
    this.confirmDeleteTarget.set(col);
  }

  protected confirmDeleteCollection(): void {
    const col = this.confirmDeleteTarget();
    if (!col) return;

    this.api
      .deleteCollection(col.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.confirmDeleteTarget.set(null);
          this.loadCollections();
          this.toast.show(`Đã chuyển bộ đề "${col.title}" vào Thùng rác (các đề gốc vẫn được giữ nguyên).`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.confirmDeleteTarget.set(null);
          this.toast.show(extractApiError(err, 'Không thể xóa bộ đề.'), 'danger');
        },
      });
  }

  private loadCollections(): void {
    this.api
      .getCollections()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (list) => this.collections.set(list) });
  }
}
