import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { PaperSize } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-answer-sheets',
  standalone: true,
  imports: [FormsModule, EfIcon],
  templateUrl: './answer-sheets.html',
  styleUrl: './answer-sheets.css',
})
export class LecturerAnswerSheetsPage {
  private readonly toast = inject(ToastService);

  protected readonly questionCount = signal(40);
  protected readonly paperSize = signal<PaperSize>('A4');
  protected readonly headerName = signal('Mẫu chuẩn THPT Chu Văn An');
  protected readonly showIdBoxes = signal(true);
  protected readonly options = ['A', 'B', 'C', 'D'];

  protected readonly questionNumbers = computed(() =>
    Array.from({ length: this.questionCount() }, (_, i) => i + 1),
  );

  protected exportOmrPdf(): void {
    this.toast.show(
      `Đang xuất PDF Phiếu tô (${this.paperSize()} · ${this.questionCount()} câu)...`,
      'success',
    );
  }
}
