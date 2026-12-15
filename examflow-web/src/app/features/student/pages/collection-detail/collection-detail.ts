import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ToastService } from '@core/services/toast';
import { CollectionDetail, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-collection-detail', standalone: true,
  imports: [RouterLink, EfIcon, FormsModule],
  templateUrl: './collection-detail.html', styleUrl: './collection-detail.css',
})
export class StudentCollectionDetailPage implements OnInit {
  private readonly api = inject(StudentApi);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);
  protected readonly detail = signal<CollectionDetail | null>(null);
  protected readonly error = signal('');
  protected search = '';
  protected readonly selected = signal<number[]>([]);
  protected readonly saving = signal(false);
  protected visibleExams() {
    const query = this.search.trim().toLocaleLowerCase();
    return this.detail()?.exams.filter(exam => exam.title.toLocaleLowerCase().includes(query)) ?? [];
  }
  protected toggle(id: number): void {
    this.selected.update(ids => ids.includes(id) ? ids.filter(x => x !== id) : [...ids, id]);
  }
  protected async saveSelected(): Promise<void> {
    if (!this.selected().length || this.saving()) return;
    this.saving.set(true);
    let saved = 0;
    for (const id of this.selected()) {
      try { await firstValueFrom(this.api.addBookmark(id)); saved++; }
      catch { /* Show partial success below. */ }
    }
    this.toast.show(`Đã lưu ${saved}/${this.selected().length} đề.`, saved === this.selected().length ? 'success' : 'warning');
    this.saving.set(false);
    await this.load();
    this.selected.set([]);
  }

  ngOnInit(): void { void this.load(); }

  protected async load(): Promise<void> {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.error.set('Mã bộ đề không hợp lệ.');
      return;
    }
    try {
      this.error.set('');
      this.detail.set(await firstValueFrom(this.api.collection(id)));
    } catch { this.error.set('Không tìm thấy bộ đề hoặc không thể tải dữ liệu.'); }
  }
}
