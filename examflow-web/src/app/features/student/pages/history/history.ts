import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { STUDENT_ATTEMPTS } from '../../models/student.mock';

@Component({
  selector: 'ef-student-history',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './history.html',
  styleUrl: './history.css',
})
export class StudentHistoryPage {
  protected readonly allAttempts = STUDENT_ATTEMPTS;
  protected readonly modeFilter = signal<'ALL' | 'ONLINE' | 'OFFLINE_CHECK'>('ALL');

  protected readonly filteredAttempts = computed(() => {
    const mode = this.modeFilter();
    if (mode === 'ALL') return this.allAttempts;
    return this.allAttempts.filter((a) => a.mode === mode);
  });
}
