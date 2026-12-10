import { Component, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { studentReportsStore } from '../../models/student.mock';

@Component({
  selector: 'ef-student-reports',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './reports.html',
  styleUrl: './reports.css',
})
export class StudentReportsPage {
  protected readonly reports = computed(() => studentReportsStore());
}
