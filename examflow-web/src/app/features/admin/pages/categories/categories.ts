import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  AdminGradeLevel,
  AdminSubject,
  INITIAL_ADMIN_GRADES,
  INITIAL_ADMIN_SUBJECTS,
} from '../../models/admin.mock';

type CategoryTab = 'subjects' | 'grades';
type CategoryKind = 'SUBJECT' | 'GRADE';

@Component({
  selector: 'ef-admin-categories',
  standalone: true,
  imports: [FormsModule, EfIcon],
  host: {
    '(document:keydown.escape)': 'closeModal()',
  },
  templateUrl: './categories.html',
  styleUrl: './categories.css',
})
export class AdminCategoriesPage {
  private readonly toast = inject(ToastService);

  protected readonly activeTab = signal<CategoryTab>('subjects');
  protected readonly query = signal('');
  protected readonly subjects = signal<AdminSubject[]>(INITIAL_ADMIN_SUBJECTS);
  protected readonly grades = signal<AdminGradeLevel[]>(INITIAL_ADMIN_GRADES);

  protected readonly modalOpen = signal(false);
  protected readonly editingId = signal<number | null>(null);
  protected readonly formError = signal('');

  protected form = {
    categoryType: 'SUBJECT' as CategoryKind,
    code: '',
    name: '',
  };

  protected readonly filteredSubjects = computed(() => {
    const q = this.query().trim().toLowerCase();
    if (!q) return this.subjects();
    return this.subjects().filter(
      (s) => s.name.toLowerCase().includes(q) || s.code.toLowerCase().includes(q),
    );
  });

  protected readonly filteredGrades = computed(() => {
    const q = this.query().trim().toLowerCase();
    if (!q) return this.grades();
    return this.grades().filter(
      (g) => g.name.toLowerCase().includes(q) || g.code.toLowerCase().includes(q),
    );
  });

  protected openAddModal(): void {
    this.editingId.set(null);
    this.formError.set('');
    this.form = {
      categoryType: this.activeTab() === 'subjects' ? 'SUBJECT' : 'GRADE',
      code: '',
      name: '',
    };
    this.modalOpen.set(true);
  }

  protected openEditSubject(subject: AdminSubject): void {
    this.editingId.set(subject.id);
    this.formError.set('');
    this.form = { categoryType: 'SUBJECT', code: subject.code, name: subject.name };
    this.modalOpen.set(true);
  }

  protected openEditGrade(grade: AdminGradeLevel): void {
    this.editingId.set(grade.id);
    this.formError.set('');
    this.form = { categoryType: 'GRADE', code: grade.code, name: grade.name };
    this.modalOpen.set(true);
  }

  protected closeModal(): void {
    this.modalOpen.set(false);
    this.editingId.set(null);
    this.formError.set('');
  }

  protected toggleSubjectVisibility(subject: AdminSubject): void {
    this.subjects.update((list) =>
      list.map((s) => (s.id === subject.id ? { ...s, isHidden: !s.isHidden } : s)),
    );
    this.toast.show(
      subject.isHidden
        ? `Đã hiện môn học "${subject.name}" (BR-17).`
        : `Đã ẩn môn học "${subject.name}" (BR-17).`,
      'info',
    );
  }

  protected toggleGradeVisibility(grade: AdminGradeLevel): void {
    this.grades.update((list) =>
      list.map((g) => (g.id === grade.id ? { ...g, isHidden: !g.isHidden } : g)),
    );
    this.toast.show(
      grade.isHidden
        ? `Đã hiện lớp/khối "${grade.name}" (BR-17).`
        : `Đã ẩn lớp/khối "${grade.name}" (BR-17).`,
      'info',
    );
  }

  protected submitCategory(): void {
    const name = this.form.name.trim();
    if (!name) {
      this.formError.set('Tên danh mục không được để trống.');
      return;
    }
    const code = this.form.code.trim().toUpperCase() || this.generateCode(name);
    const editId = this.editingId();

    if (this.form.categoryType === 'SUBJECT') {
      if (editId !== null) {
        this.subjects.update((list) =>
          list.map((s) => (s.id === editId ? { ...s, code, name } : s)),
        );
        this.toast.show(`Đã cập nhật môn học "${name}".`, 'success');
      } else {
        const nextId = Math.max(0, ...this.subjects().map((s) => s.id)) + 1;
        this.subjects.update((list) => [
          ...list,
          { id: nextId, code, name, folderCount: 0, isHidden: false },
        ]);
        this.activeTab.set('subjects');
        this.toast.show(`Đã thêm môn học "${name}".`, 'success');
      }
    } else {
      if (editId !== null) {
        this.grades.update((list) => list.map((g) => (g.id === editId ? { ...g, code, name } : g)));
        this.toast.show(`Đã cập nhật lớp/khối "${name}".`, 'success');
      } else {
        const nextId = Math.max(0, ...this.grades().map((g) => g.id)) + 1;
        const nextOrder = Math.max(0, ...this.grades().map((g) => g.sortOrder)) + 1;
        this.grades.update((list) => [
          ...list,
          { id: nextId, sortOrder: nextOrder, code, name, isHidden: false },
        ]);
        this.activeTab.set('grades');
        this.toast.show(`Đã thêm lớp/khối "${name}".`, 'success');
      }
    }
    this.closeModal();
  }

  private generateCode(name: string): string {
    const clean = name.replace(/[^a-zA-Z0-9]/g, '').toUpperCase();
    return (clean.slice(0, 5) || 'CAT') + String(Date.now()).slice(-2);
  }
}
