import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { findPublicExam } from '../../data/public-library.mock';

@Component({
  selector: 'ef-library-exam-detail-page',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './library-exam-detail.html',
  styleUrl: './library-exam-detail.css',
})
export class LibraryExamDetailPage {
  protected readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);

  private readonly examId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 101)),
    {
      initialValue: 101,
    },
  );

  protected readonly exam = computed(() => findPublicExam(this.examId()));

  protected downloadCleanPdf(): void {
    this.toast.show('Đang tải PDF sạch (ẩn đáp án - BR-13).', 'success');
  }
}
