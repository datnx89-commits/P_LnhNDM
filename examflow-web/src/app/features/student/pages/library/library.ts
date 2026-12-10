import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CatalogService } from '@core/services/catalog';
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
import { StudentLibraryApiService } from '../../services/student-library';

export interface LibraryExamCardVm {
  id: number;
  title: string;
  subjectId: number;
  subjectName: string;
  gradeLevelId: number | null;
  gradeLevelName: string;
  paperSize: string;
  durationMinutes: number;
  questionCount: number;
  attemptCount: number;
  hasAnswerKey: boolean;
}

export interface LibraryCollectionCardVm {
  id: number;
  title: string;
  description: string;
  subjectName: string;
  gradeLevelName: string;
  examIds: number[];
  examCount: number;
}

@Component({
  selector: 'ef-student-library',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './library.html',
  styleUrl: './library.css',
})
export class StudentLibraryPage implements OnInit {
  private readonly toast = inject(ToastService);
  private readonly catalog = inject(CatalogService);
  private readonly api = inject(StudentLibraryApiService);

  protected readonly subjects = computed(() =>
    this.catalog.subjects().length > 0 ? this.catalog.subjects() : STUDENT_SUBJECTS,
  );
  protected readonly grades = computed(() =>
    this.catalog.gradeLevels().length > 0 ? this.catalog.gradeLevels() : STUDENT_GRADES,
  );

  protected readonly activeTab = signal<'exams' | 'collections'>('exams');
  protected readonly query = signal('');
  protected readonly selectedSubjectId = signal<number | null>(null);
  protected readonly selectedGradeId = signal<number | null>(null);

  private readonly apiExams = signal<LibraryExamCardVm[] | null>(null);
  private readonly apiCollections = signal<LibraryCollectionCardVm[] | null>(null);
  private readonly apiBookmarkedIds = signal<Set<number> | null>(null);

  protected readonly filteredExams = computed<LibraryExamCardVm[]>(() => {
    const live = this.apiExams();
    if (live !== null) {
      return live;
    }

    const q = this.query().trim().toLowerCase();
    const subjectId = this.selectedSubjectId();
    const gradeId = this.selectedGradeId();
    return STUDENT_EXAMS.filter((exam) => {
      if (subjectId !== null && exam.subjectId !== subjectId) return false;
      if (gradeId !== null && exam.gradeLevelId !== gradeId) return false;
      if (q && !exam.title.toLowerCase().includes(q) && !exam.subjectName.toLowerCase().includes(q)) {
        return false;
      }
      return true;
    });
  });

  protected readonly filteredCollections = computed<LibraryCollectionCardVm[]>(() => {
    const live = this.apiCollections();
    if (live !== null) {
      return live;
    }

    const q = this.query().trim().toLowerCase();
    return STUDENT_COLLECTIONS.filter(
      (col) => !q || col.title.toLowerCase().includes(q) || col.subjectName.toLowerCase().includes(q),
    ).map((col) => ({ ...col, examCount: col.examIds.length }));
  });

  constructor() {
    effect(() => {
      const q = this.query();
      const subjectId = this.selectedSubjectId();
      const gradeId = this.selectedGradeId();
      this.fetchExams(q, subjectId, gradeId);
      this.fetchCollections(q, subjectId, gradeId);
    });
  }

  ngOnInit(): void {
    this.catalog.loadMetadata(
      STUDENT_SUBJECTS.map((s) => ({ id: s.id, name: s.name })),
      STUDENT_GRADES.map((g, idx) => ({ id: g.id, name: g.name, sortOrder: idx + 1 })),
    );
  }

  protected isBookmarked(examId: number): boolean {
    const live = this.apiBookmarkedIds();
    return live !== null ? live.has(examId) : studentBookmarkedIds().includes(examId);
  }

  protected onToggleBookmark(examId: number): void {
    const currentlyBookmarked = this.isBookmarked(examId);
    const live = this.apiBookmarkedIds();

    if (live !== null) {
      const request$ = currentlyBookmarked
        ? this.api.removeBookmark(examId)
        : this.api.addBookmark(examId);

      request$.subscribe({
        next: () => {
          const nextSet = new Set(live);
          if (currentlyBookmarked) {
            nextSet.delete(examId);
          } else {
            nextSet.add(examId);
          }
          this.apiBookmarkedIds.set(nextSet);
          this.toast.show(
            currentlyBookmarked ? 'Đã bỏ đề khỏi danh sách yêu thích.' : 'Đã lưu đề vào danh sách yêu thích.',
            currentlyBookmarked ? 'info' : 'success',
          );
        },
        error: () => this.toast.show('Không thể cập nhật danh sách yêu thích.', 'warning'),
      });
      return;
    }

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

  private fetchExams(q: string, subjectId: number | null, gradeLevelId: number | null): void {
    this.api.searchExams({ q, subjectId, gradeLevelId, page: 1, pageSize: 50 }).subscribe({
      next: (res) => {
        this.apiExams.set(
          res.items.map((item) => ({
            id: item.id,
            title: item.title,
            subjectId: item.subjectId,
            subjectName: item.subjectName,
            gradeLevelId: item.gradeLevelId ?? null,
            gradeLevelName: item.gradeLevelName ?? 'Chung',
            paperSize: item.defaultPaperSize,
            durationMinutes: Math.max(15, item.questionCount * 2),
            questionCount: item.questionCount,
            attemptCount: item.onlineAttemptCount,
            hasAnswerKey: item.hasAnswerKey,
          })),
        );
        this.apiBookmarkedIds.set(new Set(res.items.filter((i) => i.isBookmarked).map((i) => i.id)));
      },
      error: () => {
        this.apiExams.set(null);
        this.apiBookmarkedIds.set(null);
      },
    });
  }

  private fetchCollections(q: string, subjectId: number | null, gradeLevelId: number | null): void {
    this.api.searchCollections(subjectId, gradeLevelId, q, 1, 50).subscribe({
      next: (res) => {
        this.apiCollections.set(
          res.items.map((col) => ({
            id: col.id,
            title: col.title,
            description: col.description ?? '',
            subjectName: col.subjectName,
            gradeLevelName: col.gradeLevelName ?? 'Chung',
            examIds: Array.from({ length: col.examCount }, (_, i) => i + 1),
            examCount: col.examCount,
          })),
        );
      },
      error: () => this.apiCollections.set(null),
    });
  }
}
