import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { ErrorReport, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-reports', standalone: true,
  imports: [RouterLink, FormsModule],
  templateUrl: './reports.html', styleUrl: './reports.css',
})
export class StudentReportsPage implements OnInit {
  private readonly api = inject(StudentApi);
  private readonly toast = inject(ToastService);
  protected readonly reports = signal<ErrorReport[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected search = '';
  protected status = 'ALL';
  protected filtered(): ErrorReport[] {
    const query = this.search.trim().toLocaleLowerCase();
    return this.reports().filter(r =>
      (this.status === 'ALL' || r.status === this.status) &&
      (!query || `${r.examTitle ?? ''} ${r.description} ${r.category}`.toLocaleLowerCase().includes(query)));
  }

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try { this.reports.set(await firstValueFrom(this.api.reports())); }
    catch { this.error.set('Không tải được báo cáo đã gửi.'); }
    finally { this.loading.set(false); }
  }
  protected async withdraw(id: number): Promise<void> {
    try {
      await firstValueFrom(this.api.withdrawReport(id));
      this.toast.show('Đã thu hồi báo cáo.', 'success');
      await this.load();
    } catch { this.toast.show('Không thể thu hồi báo cáo đang xử lý.', 'warning'); }
  }
}
