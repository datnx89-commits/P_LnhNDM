import { DatePipe } from '@angular/common';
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
  FolderDetail,
  FolderNode,
  LecturerExamSummary,
  VisibilityMode,
} from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-repository',
  standalone: true,
  imports: [DatePipe, RouterLink, FormsModule, EfIcon],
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
  protected readonly collapsedFolderIds = signal<Set<number>>(new Set());
  protected readonly searchQuery = signal('');
  protected readonly visibilityFilter = signal<'' | VisibilityMode>('');

  protected readonly showNewFolderModal = signal(false);
  protected readonly newFolderParentId = signal('');
  protected readonly newFolderSubjectId = signal('');
  protected readonly newFolderGradeId = signal('');
  protected readonly newFolderName = signal('');
  protected readonly newFolderSortOrder = signal(0);

  protected readonly publishTarget = signal<LecturerExamSummary | null>(null);
  protected readonly publishVisibility = signal<VisibilityMode>('PUBLIC');
  protected readonly publishAnswerMode = signal<AnswerVisibilityMode>('WITH_ANSWERS');

  protected readonly moveTarget = signal<LecturerExamSummary | null>(null);
  protected readonly moveFolderId = signal<number>(0);

  protected readonly folderActionTarget = signal<FolderNode | null>(null);
  protected readonly folderDetail = signal<FolderDetail | null>(null);
  protected readonly folderRenameText = signal('');
  protected readonly folderEditSortOrder = signal(0);
  protected readonly folderEditSubjectId = signal('');
  protected readonly folderEditGradeId = signal('');
  protected readonly folderEditParentId = signal('');

  protected readonly confirmDeleteExamTarget = signal<LecturerExamSummary | null>(null);
  protected readonly confirmDeleteFolderTarget = signal<FolderNode | null>(null);

  protected readonly selectedExamIds = signal<Set<number>>(new Set());
  protected readonly reviewRequestedExamIds = signal<Set<number>>(new Set());
  protected readonly showBulkMoveModal = signal(false);
  protected readonly bulkMoveFolderId = signal<number>(0);
  protected readonly showBulkPublishModal = signal(false);
  protected readonly bulkVisibility = signal<VisibilityMode>('PUBLIC');
  protected readonly bulkAnswerMode = signal<AnswerVisibilityMode>('WITH_ANSWERS');
  protected readonly showBulkDeleteModal = signal(false);

  protected readonly allVisibleExamsSelected = computed(() => {
    const visible = this.filteredExams();
    const selected = this.selectedExamIds();
    return visible.length > 0 && visible.every((e) => selected.has(e.id));
  });

  protected readonly parentFolderIds = computed(() => {
    const ids = new Set<number>();
    for (const f of this.folders()) {
      if (f.parentId !== null) ids.add(f.parentId);
    }
    return ids;
  });

  protected readonly visibleFolders = computed(() => {
    const all = this.folders();
    const collapsed = this.collapsedFolderIds();
    if (collapsed.size === 0) return all;

    const byId = new Map(all.map((f) => [f.id, f]));
    return all.filter((f) => {
      let parentId = f.parentId;
      while (parentId !== null) {
        if (collapsed.has(parentId)) return false;
        parentId = byId.get(parentId)?.parentId ?? null;
      }
      return true;
    });
  });

  protected readonly breadcrumbFolders = computed(() => {
    const id = this.activeFolderId();
    if (id === null) return [];
    const byId = new Map(this.folders().map((f) => [f.id, f]));
    const trail: FolderNode[] = [];
    let current = byId.get(id) ?? null;
    while (current) {
      trail.unshift(current);
      current = current.parentId !== null ? byId.get(current.parentId) ?? null : null;
    }
    return trail;
  });

  protected readonly displayedFolders = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const all = this.folders();
    if (q) {
      return all.filter((f) =>
        `${f.name} ${f.subjectName ?? ''} ${f.gradeLevelName ?? ''}`.toLowerCase().includes(q),
      );
    }
    const activeId = this.activeFolderId();
    return all.filter((f) => f.parentId === activeId);
  });

  protected folderPathLabel(folder: FolderNode): string {
    const byId = new Map(this.folders().map((f) => [f.id, f]));
    const parts: string[] = [];
    let parentId = folder.parentId;
    while (parentId !== null) {
      const parent = byId.get(parentId);
      if (!parent) break;
      parts.unshift(parent.name);
      parentId = parent.parentId;
    }
    return parts.length > 0 ? parts.join(' › ') : 'Kho của tôi';
  }

  protected readonly selectedParentFolder = computed(() => {
    const id = Number(this.newFolderParentId());
    return id ? this.folders().find((f) => f.id === id) ?? null : null;
  });

  protected readonly validEditParents = computed(() => {
    const target = this.folderActionTarget();
    if (!target || target.level === 1) return [];
    const all = this.folders();
    if (target.level === 2) {
      return all.filter((f) => f.level === 1);
    }
    const blocked = this.collectFolderIds(target.id, all);
    return all.filter((f) => f.level >= 2 && !blocked.has(f.id));
  });

  protected readonly filteredExams = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const vis = this.visibilityFilter();
    const folderId = this.activeFolderId();
    const isSearching = Boolean(q || vis);

    if (!isSearching) {
      // Giống Google Drive: chỉ hiện đề nằm trực tiếp trong thư mục đang mở.
      if (folderId === null) return [];
      return this.exams().filter((exam) => exam.folderId === folderId);
    }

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
    this.loadCatalogMetadata();
  }

  private loadCatalogMetadata(): void {
    this.catalogService
      .getMetadata()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (meta) => {
          this.subjects.set(meta.subjects);
          this.gradeLevels.set(meta.gradeLevels);
          if (!this.newFolderSubjectId() && meta.subjects[0]?.id) {
            this.newFolderSubjectId.set(String(meta.subjects[0].id));
          }
          if (!this.newFolderGradeId() && meta.gradeLevels[0]?.id) {
            this.newFolderGradeId.set(String(meta.gradeLevels[0].id));
          }
        },
      });
  }

  protected materialLabel(type: string): string {
    if (type === 'WORKSHEET') return 'Phiếu bài tập';
    if (type === 'PRACTICE') return 'Đề ôn tập';
    return 'Đề trắc nghiệm';
  }

  protected openFolder(folderId: number): void {
    this.activeFolderId.set(folderId);
    this.searchQuery.set('');
    this.selectedExamIds.set(new Set());
    const byId = new Map(this.folders().map((f) => [f.id, f]));
    this.collapsedFolderIds.update((prev) => {
      const next = new Set(prev);
      let current = byId.get(folderId) ?? null;
      while (current && current.parentId !== null) {
        next.delete(current.parentId);
        current = byId.get(current.parentId) ?? null;
      }
      return next;
    });
  }

  protected goUpFolder(): void {
    const trail = this.breadcrumbFolders();
    const current = trail[trail.length - 1];
    this.activeFolderId.set(current?.parentId ?? null);
    this.searchQuery.set('');
    this.selectedExamIds.set(new Set());
  }

  protected toggleExamSelect(examId: number): void {
    this.selectedExamIds.update((prev) => {
      const next = new Set(prev);
      if (next.has(examId)) next.delete(examId);
      else next.add(examId);
      return next;
    });
  }

  protected toggleSelectAllExams(): void {
    const visible = this.filteredExams();
    if (this.allVisibleExamsSelected()) {
      this.selectedExamIds.set(new Set());
    } else {
      this.selectedExamIds.set(new Set(visible.map((e) => e.id)));
    }
  }

  protected clearExamSelection(): void {
    this.selectedExamIds.set(new Set());
  }

  protected openBulkMoveModal(): void {
    const firstFolder = this.folders()[0]?.id ?? 0;
    this.bulkMoveFolderId.set(this.activeFolderId() ?? firstFolder);
    this.showBulkMoveModal.set(true);
  }

  protected confirmBulkMove(): void {
    const ids = Array.from(this.selectedExamIds());
    const targetFolderId = Number(this.bulkMoveFolderId());
    if (ids.length === 0 || !targetFolderId) return;

    this.api
      .bulkMoveExams(ids, targetFolderId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.showBulkMoveModal.set(false);
          this.selectedExamIds.set(new Set());
          this.loadExams();
          this.loadFolders();
          this.toast.show(`Đã di chuyển ${res.affectedCount} bài kiểm tra.`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể di chuyển hàng loạt.'), 'danger');
        },
      });
  }

  protected openBulkPublishModal(): void {
    this.bulkVisibility.set('PUBLIC');
    this.bulkAnswerMode.set('WITH_ANSWERS');
    this.showBulkPublishModal.set(true);
  }

  protected confirmBulkPublish(): void {
    const ids = Array.from(this.selectedExamIds());
    if (ids.length === 0) return;

    this.api
      .bulkUpdateExamsVisibility(ids, this.bulkVisibility(), this.bulkAnswerMode())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.showBulkPublishModal.set(false);
          this.selectedExamIds.set(new Set());
          this.loadExams();
          this.toast.show(`Đã cập nhật hiển thị cho ${res.affectedCount} bài kiểm tra.`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể cập nhật trạng thái hàng loạt.'), 'danger');
        },
      });
  }

  protected confirmBulkDelete(): void {
    const ids = Array.from(this.selectedExamIds());
    if (ids.length === 0) return;

    this.api
      .bulkDeleteExams(ids)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.showBulkDeleteModal.set(false);
          this.selectedExamIds.set(new Set());
          this.loadExams();
          this.loadFolders();
          this.toast.show(`Đã chuyển ${res.affectedCount} bài kiểm tra vào Thùng rác (lưu 30 ngày).`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.showBulkDeleteModal.set(false);
          this.toast.show(extractApiError(err, 'Không thể xóa hàng loạt.'), 'danger');
        },
      });
  }

  protected subfolderCount(folderId: number): number {
    return this.folders().filter((f) => f.parentId === folderId).length;
  }

  protected toggleFolderCollapse(folderId: number, event: Event): void {
    event.stopPropagation();
    this.collapsedFolderIds.update((prev) => {
      const next = new Set(prev);
      if (next.has(folderId)) next.delete(folderId);
      else next.add(folderId);
      return next;
    });
  }

  protected openNewFolder(): void {
    this.newFolderName.set('');
    this.newFolderSortOrder.set(0);
    this.newFolderParentId.set(this.activeFolderId() ? String(this.activeFolderId()) : '');
    this.newFolderSubjectId.set(this.subjects()[0]?.id ? String(this.subjects()[0].id) : '');
    this.newFolderGradeId.set(this.gradeLevels()[0]?.id ? String(this.gradeLevels()[0].id) : '');
    this.showNewFolderModal.set(true);
    this.loadCatalogMetadata();
  }

  protected createFolder(): void {
    const parentId = this.newFolderParentId() ? Number(this.newFolderParentId()) : null;
    const parent = this.selectedParentFolder();
    const name = this.newFolderName().trim();
    const sortOrder = Number(this.newFolderSortOrder());

    if (!parentId && !this.newFolderSubjectId()) {
      this.toast.show('Vui lòng chọn Môn học cho thư mục cấp 1.', 'warning');
      return;
    }

    if (parent?.level === 1 && !this.newFolderGradeId()) {
      this.toast.show('Vui lòng chọn Khối / Lớp chuẩn cho thư mục cấp 2.', 'warning');
      return;
    }

    if (parent && parent.level >= 2 && !name) {
      this.toast.show('Vui lòng nhập tên thư mục con (VD: Chương 1...).', 'warning');
      return;
    }

    if (Number.isNaN(sortOrder) || sortOrder < 0) {
      this.toast.show('Thứ tự sắp xếp phải lớn hơn hoặc bằng 0.', 'warning');
      return;
    }

    const fallbackName = !parentId
      ? this.subjects().find((s) => s.id === Number(this.newFolderSubjectId()))?.name ?? ''
      : parent?.level === 1
        ? this.gradeLevels().find((g) => g.id === Number(this.newFolderGradeId()))?.name ?? ''
        : '';
    const effectiveName = (name || fallbackName).trim().toLowerCase();
    if (
      effectiveName &&
      this.folders().some((f) => f.parentId === parentId && f.name.trim().toLowerCase() === effectiveName)
    ) {
      this.toast.show(`Thư mục "${name || fallbackName}" đã tồn tại trong cùng vị trí này.`, 'warning');
      return;
    }

    const payload = {
      parentId,
      subjectId: !parentId && this.newFolderSubjectId() ? Number(this.newFolderSubjectId()) : null,
      gradeLevelId: parent?.level === 1 && this.newFolderGradeId() ? Number(this.newFolderGradeId()) : null,
      name: name || null,
      sortOrder,
    };

    this.api
      .createFolder(payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (created) => {
          this.showNewFolderModal.set(false);
          if (parentId !== null) {
            this.collapsedFolderIds.update((prev) => {
              const next = new Set(prev);
              next.delete(parentId);
              return next;
            });
          }
          this.loadFolders();
          this.toast.show(`Đã tạo thư mục "${created.name}".`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể tạo thư mục.'), 'danger');
        },
      });
  }

  protected openPublishModal(exam: LecturerExamSummary): void {
    this.publishTarget.set(exam);
    this.publishVisibility.set(exam.visibility);
    this.publishAnswerMode.set(exam.hasAnswerKey ? exam.answerVisibility : 'NONE');
  }

  protected requestExamReview(exam: LecturerExamSummary): void {
    if (this.reviewRequestedExamIds().has(exam.id)) return;
    this.api
      .requestExamReview(exam.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.reviewRequestedExamIds.update((prev) => new Set(prev).add(exam.id));
          this.toast.show(`Đã gửi thông báo đề nghị Quản trị viên duyệt lại đề "${exam.title}".`, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể gửi yêu cầu duyệt lại.'), 'danger');
        },
      });
  }

  protected savePublishSettings(): void {
    const target = this.publishTarget();
    if (!target) return;

    const answerMode: AnswerVisibilityMode =
      this.publishVisibility() === 'PUBLIC' && target.hasAnswerKey ? this.publishAnswerMode() : 'NONE';

    this.api
      .updateExamVisibility(target.id, this.publishVisibility(), answerMode)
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
    this.folderDetail.set(null);
    this.folderRenameText.set(folder.name);
    this.folderEditSortOrder.set(folder.sortOrder);
    this.folderEditSubjectId.set(folder.subjectId ? String(folder.subjectId) : '');
    this.folderEditGradeId.set(folder.gradeLevelId ? String(folder.gradeLevelId) : '');
    this.folderEditParentId.set(folder.parentId ? String(folder.parentId) : '');

    this.api
      .getFolderDetail(folder.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => this.folderDetail.set(detail),
        error: () => undefined,
      });
    this.loadCatalogMetadata();
  }

  protected saveFolderChanges(target: FolderNode): void {
    const name = this.folderRenameText().trim();
    const sortOrder = Number(this.folderEditSortOrder());
    if (!name) {
      this.toast.show('Tên thư mục không được để trống.', 'warning');
      return;
    }
    if (Number.isNaN(sortOrder) || sortOrder < 0) {
      this.toast.show('Thứ tự sắp xếp phải lớn hơn hoặc bằng 0.', 'warning');
      return;
    }

    const nextParentId =
      target.level >= 2 && this.folderEditParentId() ? Number(this.folderEditParentId()) : target.parentId;
    if (
      this.folders().some(
        (f) => f.id !== target.id && f.parentId === nextParentId && f.name.trim().toLowerCase() === name.toLowerCase(),
      )
    ) {
      this.toast.show(`Thư mục "${name}" đã tồn tại trong cùng vị trí này.`, 'warning');
      return;
    }

    const payload: {
      name: string;
      sortOrder: number;
      subjectId?: number;
      gradeLevelId?: number;
      parentId?: number;
    } = { name, sortOrder };

    if (target.level === 1 && this.folderEditSubjectId()) {
      payload.subjectId = Number(this.folderEditSubjectId());
    }
    if (target.level === 2 && this.folderEditGradeId()) {
      payload.gradeLevelId = Number(this.folderEditGradeId());
    }
    if (target.level >= 2 && this.folderEditParentId()) {
      payload.parentId = Number(this.folderEditParentId());
    }

    this.api
      .updateFolder(target.id, payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.folderActionTarget.set(null);
          this.loadFolders();
          this.loadExams();
          this.toast.show('Đã cập nhật thông tin thư mục.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể cập nhật thư mục.'), 'danger');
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
