import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';

@Component({
  selector: 'ef-select-role-page',
  standalone: true,
  templateUrl: './select-role.html',
  styleUrl: './select-role.css',
})
export class SelectRolePage {
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected chooseRole(role: 'LECTURER' | 'STUDENT'): void {
    this.session.switchRole(role);
    this.toast.show(
      role === 'LECTURER'
        ? 'Đã kích hoạt không gian làm việc Giảng viên.'
        : 'Đã kích hoạt không gian ôn tập Sinh viên.',
      'success',
    );
    this.router.navigateByUrl(this.session.workspaceUrl());
  }
}
