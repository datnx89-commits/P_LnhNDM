import { Component, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  PUBLIC_COLLECTIONS,
  PUBLIC_EXAMS,
  PUBLIC_GRADE_LEVELS,
  PUBLIC_SUBJECTS,
} from '../../data/public-library.mock';

@Component({
  selector: 'ef-library-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './library.html',
  styleUrl: './library.css',
})
export class LibraryPage {
  protected readonly subjects = PUBLIC_SUBJECTS;
  protected readonly grades = PUBLIC_GRADE_LEVELS;
  protected readonly collections = PUBLIC_COLLECTIONS;

  protected readonly activeTab = signal<'exams' | 'collections'>('exams');
  protected readonly query = signal('');
  protected readonly selectedSubjectId = signal('');
  protected readonly selectedGradeId = signal('');

  protected readonly filteredExams = computed(() => {
    const q = this.query().trim().toLowerCase();
    const subjectId = Number(this.selectedSubjectId()) || 0;
    const gradeId = Number(this.selectedGradeId()) || 0;

    return PUBLIC_EXAMS.filter((exam) => {
      if (subjectId && exam.subjectId !== subjectId) return false;
      if (gradeId && exam.gradeLevelId !== gradeId) return false;
      if (!q) return true;
      return `${exam.title} ${exam.subjectName} ${exam.gradeLevelName}`.toLowerCase().includes(q);
    });
  });

  protected applySearch(): void {
    // Reactive signals already update filteredExams immediately.
  }
}
