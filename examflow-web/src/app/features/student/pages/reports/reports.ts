import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ErrorReport, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-reports', standalone: true,
  imports: [RouterLink],
  templateUrl: './reports.html', styleUrl: './reports.css',
})
export class StudentReportsPage implements OnInit {
  private readonly api = inject(StudentApi);
  protected readonly reports = signal<ErrorReport[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try { this.reports.set(await firstValueFrom(this.api.reports())); }
    catch { this.error.set('Không tải được báo cáo đã gửi.'); }
    finally { this.loading.set(false); }
  }
}
