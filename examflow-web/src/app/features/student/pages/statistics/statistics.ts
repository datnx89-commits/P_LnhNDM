import { Component, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { STUDENT_SUBJECT_STATS } from '../../models/student.mock';

@Component({
  selector: 'ef-student-statistics',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './statistics.html',
  styleUrl: './statistics.css',
})
export class StudentStatisticsPage {
  protected readonly selectedRange = signal<'all' | '7d' | '30d'>('all');

  protected readonly stats = computed(() => {
    const range = this.selectedRange();
    return STUDENT_SUBJECT_STATS.filter((s) => s.range === range);
  });
}
