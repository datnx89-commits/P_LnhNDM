import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  STUDENT_COLLECTIONS,
  STUDENT_EXAMS,
  STUDENT_GRADES,
  STUDENT_SUBJECTS,
  studentBookmarkedIds,
  toggleStudentBookmark,
} from '../../models/student.mock';

@Component({
  selector: 'ef-student-library',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './library.html',
  styleUrl: './library.css',
})
export class StudentLibraryPage {
  private readonly toast = inject(ToastService);

  protected readonly subjects = STUDENT_SUBJECTS;
  protected readonly grades = STUDENT_GRADES;

  protected readonly activeTab = signal<'exams' | 'collections'>('exams');
  protected readonly query = signal('');
  protected readonly selectedSubjectId = signal<number | null>(null);
  protected readonly selectedGradeId = signal<number | null>(null);

  protected readonly filteredExams = computed(() => {
    const q = this.query().trim().toLowerCase();
    const subjectId = this.selectedSubjectId();
    const gradeId = this.selectedGradeId();
    return STUDENT_EXAMS.filter((exam) => {
      if (subjectId !== null && exam.subjectId !== subjectId) return false;
      if (gradeId !== null && exam.gradeLevelId !== gradeId) return false;
      if (
        q &&
        !exam.title.toLowerCase().includes(q) &&
        !exam.subjectName.toLowerCase().includes(q)
      ) {
        return false;
      }
      return true;
    });
  });

  protected readonly filteredCollections = computed(() => {
    const q = this.query().trim().toLowerCase();
    return STUDENT_COLLECTIONS.filter(
      (col) =>
        !q || col.title.toLowerCase().includes(q) || col.subjectName.toLowerCase().includes(q),
    );
  });

  protected isBookmarked(examId: number): boolean {
    return studentBookmarkedIds().includes(examId);
  }

  protected onToggleBookmark(examId: number): void {
    const added = toggleStudentBookmark(examId);
    this.toast.show(
      added ? 'Đã lưu đề vào danh sách yêu thích.' : 'Đã bỏ đề khỏi danh sách yêu thích.',
      added ? 'success' : 'info',
    );
  }

  protected downloadCleanPdf(title: string): void {
    this.toast.show(`Đang tải PDF sạch (ẩn đáp án - BR-13): ${title}`, 'success');
  }

  protected resetFilters(): void {
    this.query.set('');
    this.selectedSubjectId.set(null);
    this.selectedGradeId.set(null);
  }
}
