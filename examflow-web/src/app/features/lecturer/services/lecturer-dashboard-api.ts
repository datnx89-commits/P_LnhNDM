import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { LecturerDashboardResponse } from '../models/lecturer-dashboard.model';

@Injectable({ providedIn: 'root' })
export class LecturerDashboardApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/lecturer`;

  getDashboard(): Observable<LecturerDashboardResponse> {
    return this.http.get<LecturerDashboardResponse>(`${this.baseUrl}/dashboard`);
  }
}
