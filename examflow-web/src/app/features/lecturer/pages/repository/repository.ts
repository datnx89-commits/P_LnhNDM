import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  AnswerMode,
  LecturerExam,
  LecturerFolder,
  MOCK_EXAMS,
  MOCK_FOLDERS,
  Visibility,
} from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-repository',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './repository.html',
  styleUrl: './repository.css',
})
export class LecturerRepositoryPage {
  private readonly toast = inject(ToastService);

  protected readonly folders = signal<LecturerFolder[]>([...MOCK_FOLDERS]);
  protected readonly exams = signal<LecturerExam[]>([...MOCK_EXAMS]);

  protected readonly activeFolderId = signal<number | null>(null);
  protected readonly searchQuery = signal('');
  protected readonly visibilityFilter = signal<'' | Visibility>('');

  protected readonly showNewFolderModal = signal(false);
  protected readonly newFolderParentId = signal('');
  protected readonly newFolderSubject = signal('Toán học');
  protected readonly newFolderName = signal('');

  protected readonly publishTarget = signal<LecturerExam | null>(null);
  protected readonly publishVisibility = signal<Visibility>('PUBLIC');
  protected readonly publishAnswerMode = signal<AnswerMode>('WITH_ANSWERS');

  protected readonly moveTarget = signal<LecturerExam | null>(null);
  protected readonly moveFolderId = signal<number>(2);

  protected readonly folderActionTarget = signal<LecturerFolder | null>(null);
  protected readonly folderRenameText = signal('');

  protected readonly filteredExams = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const vis = this.visibilityFilter();
    const folderId = this.activeFolderId();
    const allFolders = this.folders();
    const descendantIds = folderId === null ? null : this.collectFolderIds(folderId, allFolders);

    return this.exams().filter((exam) => {
      if (descendantIds && !descendantIds.has(exam.folderId)) return false;
      if (vis && exam.visibility !== vis) return false;
      if (q && !`${exam.title} ${exam.folderPath} ${exam.subjectName}`.toLowerCase().includes(q)) {
        return false;
      }
      return true;
    });
  });

  protected materialLabel(type: LecturerExam['materialType']): string {
    if (type === 'WORKSHEET') return 'Phiếu bài tập';
    if (type === 'PRACTICE') return 'Đề ôn tập';
    return 'Đề trắc nghiệm';
  }

  protected openNewFolder(): void {
    this.newFolderName.set('');
    this.newFolderParentId.set('');
    this.showNewFolderModal.set(true);
  }

  protected createFolder(): void {
    const name = this.newFolderName().trim();
    if (!name) {
      this.toast.show('Vui lòng nhập tên thư mục.', 'warning');
      return;
    }
    const parentId = this.newFolderParentId() ? Number(this.newFolderParentId()) : null;
    const parent = this.folders().find((f) => f.id === parentId);
    const level = parent ? Math.min(3, parent.level + 1) : 1;
    const nextId = Math.max(0, ...this.folders().map((f) => f.id)) + 1;
    this.folders.update((list) => [
      ...list,
      {
        id: nextId,
        name,
        level,
        parentId,
        subjectId: 1,
        subjectName: this.newFolderSubject(),
      },
    ]);
    this.showNewFolderModal.set(false);
    this.toast.show(`Đã tạo thư mục "${name}" (C${level}).`, 'success');
  }

  protected openPublishModal(exam: LecturerExam): void {
    this.publishTarget.set(exam);
    this.publishVisibility.set(exam.visibility);
    this.publishAnswerMode.set(exam.answerMode);
  }

  protected savePublishSettings(): void {
    const target = this.publishTarget();
    if (!target) return;
    this.exams.update((list) =>
      list.map((e) =>
        e.id === target.id
          ? { ...e, visibility: this.publishVisibility(), answerMode: this.publishAnswerMode() }
          : e,
      ),
    );
    this.publishTarget.set(null);
    this.toast.show('Đã cập nhật trạng thái công khai.', 'success');
  }

  protected cloneExam(exam: LecturerExam): void {
    const nextId = Math.max(0, ...this.exams().map((e) => e.id)) + 1;
    this.exams.update((list) => [
      {
        ...exam,
        id: nextId,
        title: `${exam.title} (Bản sao)`,
        visibility: 'PRIVATE',
        updatedAt: 'Hôm nay',
      },
      ...list,
    ]);
    this.toast.show('Đã nhân bản đề sang trạng thái Riêng tư (BR-10).', 'success');
  }

  protected openMoveModal(exam: LecturerExam): void {
    this.moveTarget.set(exam);
    this.moveFolderId.set(exam.folderId);
  }

  protected confirmMoveExam(): void {
    const target = this.moveTarget();
    if (!target) return;
    const dest = this.folders().find((f) => f.id === this.moveFolderId());
    if (!dest) return;
    this.exams.update((list) =>
      list.map((e) =>
        e.id === target.id
          ? { ...e, folderId: dest.id, folderPath: `${dest.subjectName} / ${dest.name}` }
          : e,
      ),
    );
    this.moveTarget.set(null);
    this.toast.show(`Đã di chuyển đề vào thư mục "${dest.name}".`, 'success');
  }

  protected deleteExamToTrash(exam: LecturerExam): void {
    this.exams.update((list) => list.filter((e) => e.id !== exam.id));
    this.toast.show(`Đã chuyển "${exam.title}" vào Thùng rác (30 ngày).`, 'info');
  }

  protected openFolderActions(folder: LecturerFolder): void {
    this.folderActionTarget.set(folder);
    this.folderRenameText.set(folder.name);
  }

  protected renameFolder(folder: LecturerFolder): void {
    const name = this.folderRenameText().trim();
    if (!name) return;
    this.folders.update((list) => list.map((f) => (f.id === folder.id ? { ...f, name } : f)));
    this.folderActionTarget.set(null);
    this.toast.show('Đã đổi tên thư mục.', 'success');
  }

  protected publishFolderExams(folder: LecturerFolder): void {
    const ids = this.collectFolderIds(folder.id, this.folders());
    this.exams.update((list) =>
      list.map((e) => (ids.has(e.folderId) ? { ...e, visibility: 'PUBLIC' } : e)),
    );
    this.folderActionTarget.set(null);
    this.toast.show('Đã công khai hàng loạt các đề trong thư mục.', 'success');
  }

  protected deleteFolderToTrash(folder: LecturerFolder): void {
    const ids = this.collectFolderIds(folder.id, this.folders());
    this.folders.update((list) => list.filter((f) => !ids.has(f.id)));
    if (this.activeFolderId() !== null && ids.has(this.activeFolderId()!)) {
      this.activeFolderId.set(null);
    }
    this.folderActionTarget.set(null);
    this.toast.show(`Đã chuyển thư mục "${folder.name}" vào Thùng rác (30 ngày).`, 'info');
  }

  private collectFolderIds(rootId: number, all: LecturerFolder[]): Set<number> {
    const ids = new Set<number>([rootId]);
    let added = true;
    while (added) {
      added = false;
      for (const f of all) {
        if (f.parentId !== null && ids.has(f.parentId) && !ids.has(f.id)) {
          ids.add(f.id);
          added = true;
        }
      }
    }
    return ids;
  }
}
