import { Component, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  STUDENT_ATTEMPTS,
  STUDENT_EXAMS,
  STUDENT_SUBJECT_STATS,
  studentBookmarkedIds,
} from '../../models/student.mock';

@Component({
  selector: 'ef-student-dashboard',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class StudentDashboardPage {
  protected readonly completedAttempts = STUDENT_ATTEMPTS.length;
  protected readonly publicExamsCount = STUDENT_EXAMS.length;
  protected readonly subjectStats = STUDENT_SUBJECT_STATS.filter((s) => s.range === 'all');

  protected readonly averageScore = (() => {
    const online = STUDENT_ATTEMPTS.filter((a) => a.mode === 'ONLINE');
    if (online.length === 0) return '0.0';
    const avg = online.reduce((sum, a) => sum + a.scorePercent, 0) / online.length;
    return avg.toFixed(1);
  })();

  protected readonly bookmarkedExams = computed(() => {
    const ids = studentBookmarkedIds();
    return STUDENT_EXAMS.filter((e) => ids.includes(e.id));
  });
}
