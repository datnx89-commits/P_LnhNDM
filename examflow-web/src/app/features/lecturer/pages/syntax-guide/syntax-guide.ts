import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';

@Component({
  selector: 'ef-lecturer-syntax-guide',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './syntax-guide.html',
  styleUrl: './syntax-guide.css',
})
export class LecturerSyntaxGuidePage {
  private readonly toast = inject(ToastService);

  protected readonly sampleText = `Câu 1: Thủ đô của Việt Nam là gì?
A. TP. Hồ Chí Minh
*B. Hà Nội
C. Đà Nẵng
D. Hải Phòng
Giải thích: Hà Nội là thủ đô của nước CHXHCN Việt Nam.

Câu 2: Chọn các số nguyên tố:
*A. 2
*B. 3
C. 4
*D. 5`;

  protected downloadSample(): void {
    const blob = new Blob([this.sampleText], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'sample_exam.txt';
    a.click();
    URL.revokeObjectURL(url);
    this.toast.show('Đã tải xuống sample_exam.txt.', 'info');
  }
}
