import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CatalogService, GradeLevelOption, SubjectOption } from '@core/services/catalog';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import {
  AnswerVisibilityMode,
  FolderNode,
  LecturerExamSummary,
  VisibilityMode,
} from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-repository',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './repository.html',
  styleUrl: './repository.css',
})
export class LecturerRepositoryPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly catalogService = inject(CatalogService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly folders = signal<FolderNode[]>([]);
  protected readonly exams = signal<LecturerExamSummary[]>([]);
  protected readonly subjects = signal<SubjectOption[]>([]);
  protected readonly gradeLevels = signal<GradeLevelOption[]>([]);

  protected readonly activeFolderId = signal<number | null>(null);
  protected readonly searchQuery = signal('');
  protected readonly visibilityFilter = signal<'' | VisibilityMode>('');

  protected readonly showNewFolderModal = signal(false);
  protected readonly newFolderParentId = signal('');
  protected readonly newFolderSubjectId = signal('');
  protected readonly newFolderGradeId = signal('');
  protected readonly newFolderName = signal('');

  protected readonly publishTarget = signal<LecturerExamSummary | null>(null);
  protected readonly publishVisibility = signal<VisibilityMode>('PUBLIC');
  protected readonly publishAnswerMode = signal<AnswerVisibilityMode>('WITH_ANSWERS');

  protected readonly moveTarget = signal<LecturerExamSummary | null>(null);
  protected readonly moveFolderId = signal<number>(0);

  protected readonly folderActionTarget = signal<FolderNode | null>(null);
  protected readonly folderRenameText = signal('');

  protected readonly confirmDeleteExamTarget = signal<LecturerExamSummary | null>(null);
  protected readonly confirmDeleteFolderTarget = signal<FolderNode | null>(null);

  protected readonly selectedParentFolder = computed(() => {
    const id = Number(this.newFolderParentId());
    return id ? this.folders().find((f) => f.id === id) ?? null : null;
  });

  protected readonly filteredExams = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const vis = this.visibilityFilter();
    const folderId = this.activeFolderId();
    const descendantIds = folderId === null ? null : this.collectFolderIds(folderId, this.folders());

    return this.exams().filter((exam) => {
      if (descendantIds && !descendantIds.has(exam.folderId)) return false;
      if (vis && exam.visibility !== vis) return false;
      if (q && !`${exam.title} ${exam.folderPath} ${exam.subjectName}`.toLowerCase().includes(q)) {
        return false;
      }
      return true;
    });
  });

  ngOnInit(): void {
    this.loadFolders();
    this.loadExams();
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

  protected materialLabel(type: string): string {
    if (type === 'WORKSHEET') return 'Phiếu bài tập';
    if (type === 'PRACTICE') return 'Đề ôn tập';
    return 'Đề trắc nghiệm';
  }

  protected openNewFolder(): void {
    this.newFolderName.set('');
    this.newFolderParentId.set('');
    this.newFolderSubjectId.set(this.subjects()[0]?.id ? String(this.subjects()[0].id) : '');
    this.newFolderGradeId.set(this.gradeLevels()[0]?.id ? String(this.gradeLevels()[0].id) : '');
    this.showNewFolderModal.set(true);
  }

  protected createFolder(): void {
    const parentId = this.newFolderParentId() ? Number(this.newFolderParentId()) : null;
    const parent = this.selectedParentFolder();

    const payload = {
      parentId,
      subjectId: !parentId && this.newFolderSubjectId() ? Number(this.newFolderSubjectId()) : null,
      gradeLevelId: parent?.level === 1 && this.newFolderGradeId() ? Number(this.newFolderGradeId()) : null,
      name: this.newFolderName().trim() || null,
    };

    this.api
      .createFolder(payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (created) => {
          this.showNewFolderModal.set(false);
          this.loadFolders();
          this.toast.show(`Đã tạo thư mục "${created.name}" (C${created.level}).`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể tạo thư mục.'), 'danger');
        },
      });
  }

  protected openPublishModal(exam: LecturerExamSummary): void {
    this.publishTarget.set(exam);
    this.publishVisibility.set(exam.visibility);
    this.publishAnswerMode.set(exam.answerVisibility);
  }

  protected savePublishSettings(): void {
    const target = this.publishTarget();
    if (!target) return;

    this.api
      .updateExamVisibility(target.id, this.publishVisibility(), this.publishAnswerMode())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.publishTarget.set(null);
          this.loadExams();
          this.toast.show('Đã cập nhật trạng thái công khai.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể cập nhật trạng thái.'), 'danger');
        },
      });
  }

  protected cloneExam(exam: LecturerExamSummary): void {
    this.api
      .cloneExam(exam.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.loadExams();
          this.toast.show('Đã nhân bản đề sang trạng thái Riêng tư.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể nhân bản đề.'), 'danger');
        },
      });
  }

  protected openMoveModal(exam: LecturerExamSummary): void {
    this.moveTarget.set(exam);
    this.moveFolderId.set(exam.folderId);
  }

  protected confirmMoveExam(): void {
    const target = this.moveTarget();
    if (!target) return;

    this.api
      .moveExam(target.id, Number(this.moveFolderId()))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.moveTarget.set(null);
          this.loadExams();
          this.loadFolders();
          this.toast.show('Đã di chuyển bài kiểm tra thành công.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể di chuyển bài kiểm tra.'), 'danger');
        },
      });
  }

  protected deleteExamToTrash(exam: LecturerExamSummary): void {
    this.confirmDeleteExamTarget.set(exam);
  }

  protected confirmDeleteExam(): void {
    const exam = this.confirmDeleteExamTarget();
    if (!exam) return;

    this.api
      .deleteExam(exam.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.confirmDeleteExamTarget.set(null);
          this.loadExams();
          this.loadFolders();
          this.toast.show(`Đã chuyển "${exam.title}" vào Thùng rác (lưu 30 ngày).`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.confirmDeleteExamTarget.set(null);
          this.toast.show(extractApiError(err, 'Không thể xóa bài kiểm tra.'), 'danger');
        },
      });
  }

  protected openFolderActions(folder: FolderNode): void {
    this.folderActionTarget.set(folder);
    this.folderRenameText.set(folder.name);
  }

  protected renameFolder(target: FolderNode): void {
    const name = this.folderRenameText().trim();
    if (!name) return;

    this.api
      .updateFolder(target.id, { name })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.folderActionTarget.set(null);
          this.loadFolders();
          this.loadExams();
          this.toast.show('Đã đổi tên thư mục.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể đổi tên thư mục.'), 'danger');
        },
      });
  }

  protected publishFolderExams(target: FolderNode): void {
    this.api
      .updateFolderVisibility(target.id, 'PUBLIC', 'WITH_ANSWERS')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.folderActionTarget.set(null);
          this.loadExams();
          this.toast.show(`Đã công khai toàn bộ đề trong thư mục "${target.name}".`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể công khai thư mục.'), 'danger');
        },
      });
  }

  protected deleteFolderToTrash(target: FolderNode): void {
    this.folderActionTarget.set(null);
    this.confirmDeleteFolderTarget.set(target);
  }

  protected confirmDeleteFolder(): void {
    const target = this.confirmDeleteFolderTarget();
    if (!target) return;

    this.api
      .deleteFolder(target.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          if (this.activeFolderId() === target.id) {
            this.activeFolderId.set(null);
          }
          this.confirmDeleteFolderTarget.set(null);
          this.loadFolders();
          this.loadExams();
          this.toast.show(`Đã chuyển thư mục "${target.name}" vào Thùng rác (lưu 30 ngày).`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.confirmDeleteFolderTarget.set(null);
          this.toast.show(extractApiError(err, 'Không thể xóa thư mục.'), 'danger');
        },
      });
  }

  private loadFolders(): void {
    this.api
      .getFolderTree()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (list) => this.folders.set(list) });
  }

  private loadExams(): void {
    this.api
      .getExams({ page: 1, pageSize: 100 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (res) => this.exams.set(res.items) });
  }

  private collectFolderIds(rootId: number, all: FolderNode[]): Set<number> {
    const result = new Set<number>([rootId]);
    let added = true;
    while (added) {
      added = false;
      for (const f of all) {
        if (f.parentId !== null && result.has(f.parentId) && !result.has(f.id)) {
          result.add(f.id);
          added = true;
        }
      }
    }
    return result;
  }
}
