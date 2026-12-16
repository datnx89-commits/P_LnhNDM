import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ParsePreviewResponse, SyntaxRulesResponse } from '../../models/authoring.model';
import { LecturerAuthoringApiService } from '../../services/lecturer-authoring-api';

@Component({
  selector: 'ef-lecturer-syntax-guide',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './syntax-guide.html',
  styleUrl: './syntax-guide.css',
})
export class LecturerSyntaxGuidePage implements OnInit {
  private readonly api = inject(LecturerAuthoringApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly rulesData = signal<SyntaxRulesResponse | null>(null);
  protected readonly sampleCount = signal(5);
  protected readonly includeExplanation = signal(true);
  protected readonly sandboxText = signal('');
  protected readonly sandboxResult = signal<ParsePreviewResponse | null>(null);

  ngOnInit(): void {
    this.api
      .getSyntaxRules()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.rulesData.set(res);
          this.sandboxText.set(res.sampleText);
        },
      });
  }

  protected downloadDynamicSample(format: 'txt' | 'docx'): void {
    this.api
      .downloadSampleTemplate(format, this.sampleCount(), this.includeExplanation())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `examflow_sample_${this.sampleCount()}cau.${format}`);
          this.toast.show(`Đã sinh và tải file mẫu .${format.toUpperCase()} từ server.`, 'success');
        },
        error: () => this.toast.show('Không thể sinh file mẫu.', 'danger'),
      });
  }

  protected testSandbox(): void {
    this.api
      .parsePreview(this.sandboxText())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.sandboxResult.set(res);
          this.toast.show(
            res.isValid ? `Hợp lệ (${res.questionCount} câu hỏi).` : `Có ${res.warnings.length} cảnh báo cú pháp.`,
            res.isValid ? 'success' : 'warning',
          );
        },
      });
  }
}
