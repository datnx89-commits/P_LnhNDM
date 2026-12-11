import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { INITIAL_ADMIN_STATS, SUBJECT_DISTRIBUTION } from '../../models/admin.mock';

@Component({
  selector: 'ef-admin-dashboard',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class AdminDashboardPage {
  protected readonly stats = INITIAL_ADMIN_STATS;
  protected readonly distribution = SUBJECT_DISTRIBUTION;
}
