import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminGradeLevel, AdminSubject, extractApiError } from '../../models/admin.model';
import { AdminApiService } from '../../services/admin-api';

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
export class AdminCategoriesPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly activeTab = signal<CategoryTab>('subjects');
  protected readonly query = signal('');
  protected readonly subjects = signal<AdminSubject[]>([]);
  protected readonly grades = signal<AdminGradeLevel[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly submitting = signal(false);

  protected readonly modalOpen = signal(false);
  protected readonly editingId = signal<number | null>(null);
  protected readonly originalType = signal<CategoryKind>('SUBJECT');
  protected readonly formError = signal('');

  protected form = {
    categoryType: 'SUBJECT' as CategoryKind,
    code: '',
    name: '',
    sortOrder: 1,
  };

  protected readonly filteredSubjects = computed(() => {
    const q = this.query().trim().toLowerCase();
    if (!q) return this.subjects();
    return this.subjects().filter(
      (s) => s.name.toLowerCase().includes(q) || (s.code ?? '').toLowerCase().includes(q),
    );
  });

  protected readonly filteredGrades = computed(() => {
    const q = this.query().trim().toLowerCase();
    if (!q) return this.grades();
    return this.grades().filter((g) => g.name.toLowerCase().includes(q));
  });

  ngOnInit(): void {
    this.loadCategories();
  }

  protected loadCategories(): void {
    this.loading.set(true);
    this.loadError.set('');

    forkJoin({
      subjects: this.adminApi.getSubjects(),
      grades: this.adminApi.getGradeLevels(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ subjects, grades }) => {
          this.subjects.set(subjects);
          this.grades.set(grades);
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.loadError.set(extractApiError(err, 'Không thể tải danh mục môn học và lớp/khối.'));
        },
      });
  }

  protected openAddModal(): void {
    this.editingId.set(null);
    this.formError.set('');
    const nextOrder = Math.max(0, ...this.grades().map((g) => g.sortOrder)) + 1;
    const defaultType: CategoryKind = this.activeTab() === 'subjects' ? 'SUBJECT' : 'GRADE';
    this.originalType.set(defaultType);
    this.form = {
      categoryType: defaultType,
      code: '',
      name: '',
      sortOrder: nextOrder,
    };
    this.modalOpen.set(true);
  }

  protected openEditSubject(subject: AdminSubject): void {
    this.editingId.set(subject.id);
    this.originalType.set('SUBJECT');
    this.formError.set('');
    const nextOrder = Math.max(0, ...this.grades().map((g) => g.sortOrder)) + 1;
    this.form = {
      categoryType: 'SUBJECT',
      code: subject.code ?? '',
      name: subject.name,
      sortOrder: nextOrder,
    };
    this.modalOpen.set(true);
  }

  protected openEditGrade(grade: AdminGradeLevel): void {
    this.editingId.set(grade.id);
    this.originalType.set('GRADE');
    this.formError.set('');
    this.form = {
      categoryType: 'GRADE',
      code: '',
      name: grade.name,
      sortOrder: grade.sortOrder,
    };
    this.modalOpen.set(true);
  }

  protected closeModal(): void {
    if (this.submitting()) return;
    this.modalOpen.set(false);
    this.editingId.set(null);
    this.formError.set('');
  }

  protected toggleSubjectVisibility(subject: AdminSubject): void {
    const nextHidden = !subject.isHidden;
    this.submitting.set(true);
    this.adminApi
      .updateSubject(subject.id, { isHidden: nextHidden })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.submitting.set(false);
          this.subjects.update((list) => list.map((s) => (s.id === updated.id ? updated : s)));
          this.toast.show(
            updated.isHidden
              ? `Đã ẩn môn học "${updated.name}".`
              : `Đã hiện môn học "${updated.name}".`,
            'info',
          );
        },
        error: (err) => {
          this.submitting.set(false);
          this.toast.show(extractApiError(err, 'Không thể đổi trạng thái môn học.'), 'danger');
        },
      });
  }

  protected toggleGradeVisibility(grade: AdminGradeLevel): void {
    const nextHidden = !grade.isHidden;
    this.submitting.set(true);
    this.adminApi
      .updateGradeLevel(grade.id, { isHidden: nextHidden })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.submitting.set(false);
          this.grades.update((list) => list.map((g) => (g.id === updated.id ? updated : g)));
          this.toast.show(
            updated.isHidden
              ? `Đã ẩn lớp/khối "${updated.name}".`
              : `Đã hiện lớp/khối "${updated.name}".`,
            'info',
          );
        },
        error: (err) => {
          this.submitting.set(false);
          this.toast.show(extractApiError(err, 'Không thể đổi trạng thái lớp/khối.'), 'danger');
        },
      });
  }

  protected submitCategory(): void {
    const name = this.form.name.trim();
    if (!name) {
      this.formError.set('Tên danh mục không được để trống.');
      return;
    }

    const editId = this.editingId();
    const targetType = this.form.categoryType;
    const trimmedCode = this.form.code.trim().toUpperCase();
    const sortOrder = Number(this.form.sortOrder);

    if (targetType === 'GRADE' && (Number.isNaN(sortOrder) || sortOrder < 0)) {
      this.formError.set('Thứ tự sắp xếp phải là số không âm.');
      return;
    }

    this.submitting.set(true);
    this.formError.set('');

    if (editId !== null && targetType !== this.originalType()) {
      this.adminApi
        .convertCategory({
          sourceType: this.originalType(),
          sourceId: editId,
          targetType,
          name,
          code: targetType === 'SUBJECT' ? trimmedCode || null : null,
          sortOrder: targetType === 'GRADE' ? sortOrder : null,
        })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (res) => {
            this.submitting.set(false);
            this.modalOpen.set(false);
            this.editingId.set(null);
            this.activeTab.set(res.categoryType === 'SUBJECT' ? 'subjects' : 'grades');
            this.toast.show(`Đã chuyển loại danh mục "${name}" thành công.`, 'success');
            this.loadCategories();
          },
          error: (err) => {
            this.submitting.set(false);
            this.formError.set(extractApiError(err, 'Không thể chuyển loại danh mục.'));
          },
        });
      return;
    }

    if (targetType === 'SUBJECT') {
      if (editId !== null) {
        this.adminApi
          .updateSubject(editId, {
            name,
            code: trimmedCode || null,
            clearCode: !trimmedCode,
          })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: (updated) => {
              this.submitting.set(false);
              this.modalOpen.set(false);
              this.editingId.set(null);
              this.subjects.update((list) => list.map((s) => (s.id === updated.id ? updated : s)));
              this.toast.show(`Đã cập nhật môn học "${updated.name}".`, 'success');
            },
            error: (err) => {
              this.submitting.set(false);
              this.formError.set(extractApiError(err, 'Không thể cập nhật môn học.'));
            },
          });
      } else {
        this.adminApi
          .createSubject({
            name,
            code: trimmedCode || null,
          })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: (created) => {
              this.submitting.set(false);
              this.modalOpen.set(false);
              this.subjects.update((list) =>
                [...list, created].sort((a, b) => a.name.localeCompare(b.name)),
              );
              this.activeTab.set('subjects');
              this.toast.show(`Đã thêm môn học "${created.name}".`, 'success');
            },
            error: (err) => {
              this.submitting.set(false);
              this.formError.set(extractApiError(err, 'Không thể thêm môn học.'));
            },
          });
      }
      return;
    }

    if (editId !== null) {
      this.adminApi
        .updateGradeLevel(editId, { name, sortOrder })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (updated) => {
            this.submitting.set(false);
            this.modalOpen.set(false);
            this.editingId.set(null);
            this.grades.update((list) =>
              list
                .map((g) => (g.id === updated.id ? updated : g))
                .sort((a, b) => a.sortOrder - b.sortOrder || a.id - b.id),
            );
            this.toast.show(`Đã cập nhật lớp/khối "${updated.name}".`, 'success');
          },
          error: (err) => {
            this.submitting.set(false);
            this.formError.set(extractApiError(err, 'Không thể cập nhật lớp/khối.'));
          },
        });
    } else {
      this.adminApi
        .createGradeLevel({ name, sortOrder })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (created) => {
            this.submitting.set(false);
            this.modalOpen.set(false);
            this.grades.update((list) =>
              [...list, created].sort((a, b) => a.sortOrder - b.sortOrder || a.id - b.id),
            );
            this.activeTab.set('grades');
            this.toast.show(`Đã thêm lớp/khối "${created.name}".`, 'success');
          },
          error: (err) => {
            this.submitting.set(false);
            this.formError.set(extractApiError(err, 'Không thể thêm lớp/khối.'));
          },
        });
    }
  }
}
