import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { LecturerCollection, MOCK_COLLECTIONS, Visibility } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-collections',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './collections.html',
  styleUrl: './collections.css',
})
export class LecturerCollectionsPage {
  private readonly toast = inject(ToastService);

  protected readonly collections = signal<LecturerCollection[]>([...MOCK_COLLECTIONS]);
  protected readonly search = signal('');
  protected readonly subjectFilter = signal('');
  protected readonly visibilityFilter = signal<'' | Visibility>('');

  protected readonly showCreateModal = signal(false);
  protected readonly newTitle = signal('');
  protected readonly newDescription = signal('');
  protected readonly newSubject = signal('Toán học');
  protected readonly newGrade = signal('Lớp 10A');

  protected readonly filteredCollections = computed(() => {
    const q = this.search().trim().toLowerCase();
    const subj = this.subjectFilter();
    const vis = this.visibilityFilter();
    return this.collections().filter((c) => {
      if (subj && c.subjectName !== subj) return false;
      if (vis && c.visibility !== vis) return false;
      if (q && !`${c.title} ${c.description}`.toLowerCase().includes(q)) return false;
      return true;
    });
  });

  protected openCreateModal(): void {
    this.newTitle.set('');
    this.newDescription.set('');
    this.showCreateModal.set(true);
  }

  protected createCollection(): void {
    const title = this.newTitle().trim();
    if (!title) {
      this.toast.show('Vui lòng nhập tên bộ đề.', 'warning');
      return;
    }
    const nextId = Math.max(0, ...this.collections().map((c) => c.id)) + 1;
    this.collections.update((list) => [
      {
        id: nextId,
        title,
        description: this.newDescription().trim() || 'Bộ đề ôn tập tổng hợp.',
        subjectName: this.newSubject(),
        gradeLevelName: this.newGrade(),
        visibility: 'PRIVATE',
        examIds: [],
      },
      ...list,
    ]);
    this.showCreateModal.set(false);
    this.toast.show('Đã tạo bộ đề ôn tập.', 'success');
  }

  protected deleteCollection(col: LecturerCollection): void {
    this.collections.update((list) => list.filter((c) => c.id !== col.id));
    this.toast.show('Đã xóa bộ đề (các đề gốc trong kho vẫn được giữ nguyên theo BR-15).', 'info');
  }
}
