import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { MOCK_COLLECTIONS, MOCK_EXAMS } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-collection-detail',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './collection-detail.html',
  styleUrl: './collection-detail.css',
})
export class LecturerCollectionDetailPage {
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  private readonly colId = Number(this.route.snapshot.paramMap.get('id') || 1);
  private readonly initial =
    MOCK_COLLECTIONS.find((c) => c.id === this.colId) ?? MOCK_COLLECTIONS[0];

  protected readonly collection = signal(this.initial);
  protected readonly examIds = signal<number[]>([...this.initial.examIds]);
  protected readonly showAddModal = signal(false);
  protected readonly selectedToAdd = signal<Set<number>>(new Set(this.initial.examIds));

  protected readonly publicExams = signal(MOCK_EXAMS.filter((e) => e.visibility === 'PUBLIC'));
  protected readonly collectionExams = computed(() => {
    const ids = this.examIds();
    return ids
      .map((id) => MOCK_EXAMS.find((e) => e.id === id))
      .filter((e): e is (typeof MOCK_EXAMS)[number] => Boolean(e));
  });

  protected copyShareLink(): void {
    this.toast.show('Đã sao chép Link & Mã QR bộ đề.', 'info');
  }

  protected openAddModal(): void {
    this.selectedToAdd.set(new Set(this.examIds()));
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
    this.examIds.set(Array.from(this.selectedToAdd()));
    this.showAddModal.set(false);
    this.toast.show('Đã cập nhật danh sách đề trong bộ.', 'success');
  }

  protected removeExam(id: number): void {
    this.examIds.update((list) => list.filter((item) => item !== id));
    this.toast.show('Đã gỡ đề khỏi bộ.', 'info');
  }
}
