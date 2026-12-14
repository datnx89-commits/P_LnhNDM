import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { CollectionDetail, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-collection-detail', standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './collection-detail.html', styleUrl: './collection-detail.css',
})
export class StudentCollectionDetailPage implements OnInit {
  private readonly api = inject(StudentApi);
  private readonly route = inject(ActivatedRoute);
  protected readonly detail = signal<CollectionDetail | null>(null);
  protected readonly error = signal('');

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
