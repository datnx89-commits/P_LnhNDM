import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { StudentApi, SubjectStats } from '../../services/student-api';

@Component({
  selector: 'ef-student-statistics', standalone: true,
  imports: [RouterLink],
  templateUrl: './statistics.html', styleUrl: './statistics.css',
})
export class StudentStatisticsPage implements OnInit {
  private readonly api = inject(StudentApi);
  protected readonly stats = signal<SubjectStats[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try { this.stats.set(await firstValueFrom(this.api.stats())); }
    catch { this.error.set('Không tải được thống kê.'); }
    finally { this.loading.set(false); }
  }
}
