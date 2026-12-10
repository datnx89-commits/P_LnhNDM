import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  STUDENT_EXAMS,
  studentBookmarkedIds,
  toggleStudentBookmark,
} from '../../models/student.mock';

@Component({
  selector: 'ef-student-bookmarks',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './bookmarks.html',
  styleUrl: './bookmarks.css',
})
export class StudentBookmarksPage {
  private readonly toast = inject(ToastService);

  protected readonly bookmarks = computed(() => {
    const ids = studentBookmarkedIds();
    return STUDENT_EXAMS.filter((e) => ids.includes(e.id));
  });

  protected removeBookmark(examId: number): void {
    toggleStudentBookmark(examId);
    this.toast.show('Đã bỏ đề khỏi danh sách yêu thích.', 'info');
  }
}
