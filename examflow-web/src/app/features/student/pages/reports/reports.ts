import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { studentReportsStore } from '../../models/student.mock';
import { StudentLibraryApiService } from '../../services/student-library';

export interface StudentReportRowVm {
  id: number;
  examId: number;
  examTitle: string;
  questionLabel: string;
  category: string;
  description: string;
  status: string;
  response: string | null;
}

const API_TO_CATEGORY_LABEL: Record<string, string> = {
  WRONG_ANSWER: 'Sai đáp án',
  DISPLAY_ERROR: 'Lỗi hiển thị',
  MISSING_DATA: 'Thiếu dữ kiện',
  POLICY_VIOLATION: 'Vi phạm quy định',
};

@Component({
  selector: 'ef-student-reports',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './reports.html',
  styleUrl: './reports.css',
})
export class StudentReportsPage implements OnInit {
  private readonly api = inject(StudentLibraryApiService);
  private readonly apiReports = signal<StudentReportRowVm[] | null>(null);

  protected readonly reports = computed<StudentReportRowVm[]>(() => {
    const live = this.apiReports();
    return live !== null ? live : studentReportsStore();
  });

  ngOnInit(): void {
    this.api.getMyReports(null, 1, 50).subscribe({
      next: (res) => {
        this.apiReports.set(
          res.items.map((rep) => ({
            id: rep.id,
            examId: rep.examId ?? 0,
            examTitle: rep.examTitle ?? 'Hệ thống',
            questionLabel: rep.questionOrder ? `Câu ${rep.questionOrder}` : 'Toàn đề',
            category: API_TO_CATEGORY_LABEL[rep.category] ?? rep.category,
            description: rep.description,
            status: rep.status,
            response: rep.handlerNote ?? null,
          })),
        );
      },
      error: () => this.apiReports.set(null),
    });
  }
}
