import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';

@Component({
  selector: 'ef-lecturer-syntax-guide',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './syntax-guide.html',
  styleUrl: './syntax-guide.css',
})
export class LecturerSyntaxGuidePage {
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
*D. 5

Câu 3: Nêu ngắn gọn định lý Py-ta-go trong tam giác vuông.`;
}
