import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { map, switchMap } from 'rxjs';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { PublicExamDetail, PublicLibraryApiService } from '../../services/public-library-api';

@Component({
  selector: 'ef-library-exam-detail-page',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './library-exam-detail.html',
  styleUrl: './library-exam-detail.css',
})
export class LibraryExamDetailPage implements OnInit {
  protected readonly session = inject(SessionService);
  private readonly api = inject(PublicLibraryApiService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly detail = signal<PublicExamDetail | null>(null);
  protected readonly loading = signal(true);

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        map((p) => Number(p.get('id'))),
        switchMap((id) => {
          this.loading.set(true);
          return this.api.getExamDetail(id);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => {
          this.detail.set(data);
          this.loading.set(false);
        },
        error: () => {
          this.detail.set(null);
          this.loading.set(false);
        },
      });
  }

  protected openPdfAction(): void {
    const id = this.detail()?.exam.id;
    if (!id) return;
    if (this.session.role() === 'STUDENT') {
      void this.router.navigate(['/student/exams', id]);
      return;
    }
    this.toast.show('Vui lòng đăng nhập tài khoản Sinh viên để tải PDF và làm bài.', 'info');
    void this.router.navigate(['/auth/login'], { queryParams: { returnUrl: `/student/exams/${id}` } });
  }
}
