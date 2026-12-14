import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { LecturerExamDetail } from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-exam-detail',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './exam-detail.html',
  styleUrl: './exam-detail.css',
})
export class LecturerExamDetailPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly exam = signal<LecturerExamDetail | null>(null);
  protected readonly questions = computed(() => this.exam()?.questions ?? []);
  protected readonly shareUrl = computed(() => {
    const slug = this.exam()?.shareSlug;
    return slug ? `${window.location.origin}/share/${slug}` : '';
  });

  protected readonly showExportModal = signal(false);
  protected readonly showShareModal = signal(false);
  protected readonly exportPaper = signal<'A4' | 'A5' | 'B5' | 'LETTER'>('A4');
  protected readonly exportVariants = signal('1');
  protected readonly exportIncludeKey = signal(true);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!id) return;

    this.loading.set(true);
    this.api
      .getExamDetail(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.loading.set(false);
          this.exam.set(detail);
        },
        error: () => {
          this.loading.set(false);
        },
      });
  }

  protected downloadPdf(): void {
    this.showExportModal.set(false);
    this.toast.show(
      `Tính năng xuất PDF (${this.exportPaper()} · ${this.exportVariants()} mã đề) thuộc phần TV2.`,
      'info',
    );
  }
}
