import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  STUDENT_EXAMS,
  studentBookmarkedIds,
  toggleStudentBookmark,
} from '../../models/student.mock';
import { StudentLibraryApiService } from '../../services/student-library';

export interface BookmarkCardVm {
  id: number;
  title: string;
  subjectName: string;
  gradeLevelName: string;
  paperSize: string;
  durationMinutes: number;
  questionCount: number;
}

@Component({
  selector: 'ef-student-bookmarks',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './bookmarks.html',
  styleUrl: './bookmarks.css',
})
export class StudentBookmarksPage implements OnInit {
  private readonly toast = inject(ToastService);
  private readonly api = inject(StudentLibraryApiService);

  private readonly apiBookmarks = signal<BookmarkCardVm[] | null>(null);

  protected readonly bookmarks = computed<BookmarkCardVm[]>(() => {
    const live = this.apiBookmarks();
    if (live !== null) {
      return live;
    }

    const ids = studentBookmarkedIds();
    return STUDENT_EXAMS.filter((e) => ids.includes(e.id));
  });

  ngOnInit(): void {
    this.api.getBookmarks(null, 1, 50).subscribe({
      next: (res) => {
        this.apiBookmarks.set(
          res.items.map((item) => ({
            id: item.id,
            title: item.title,
            subjectName: item.subjectName,
            gradeLevelName: item.gradeLevelName ?? 'Chung',
            paperSize: item.defaultPaperSize,
            durationMinutes: Math.max(15, item.questionCount * 2),
            questionCount: item.questionCount,
          })),
        );
      },
      error: () => this.apiBookmarks.set(null),
    });
  }

  protected removeBookmark(examId: number): void {
    const live = this.apiBookmarks();
    if (live !== null) {
      this.api.removeBookmark(examId).subscribe({
        next: () => {
          this.apiBookmarks.set(live.filter((item) => item.id !== examId));
          this.toast.show('Đã bỏ đề khỏi danh sách yêu thích.', 'info');
        },
        error: () => this.toast.show('Không thể bỏ lưu đề.', 'warning'),
      });
      return;
    }

    toggleStudentBookmark(examId);
    this.toast.show('Đã bỏ đề khỏi danh sách yêu thích.', 'info');
  }
}
