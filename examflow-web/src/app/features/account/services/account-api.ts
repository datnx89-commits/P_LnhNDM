import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  ChangePasswordRequest,
  NotificationItem,
  PagedNotificationsResponse,
  UpdateProfileRequest,
  UserProfile,
} from '../models/account.model';

@Injectable({ providedIn: 'root' })
export class AccountApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/me`;

  getProfile(): Observable<UserProfile> {
    return this.http.get<UserProfile>(`${this.baseUrl}/profile`);
  }

  updateProfile(payload: UpdateProfileRequest): Observable<UserProfile> {
    return this.http.patch<UserProfile>(`${this.baseUrl}/profile`, payload);
  }

  uploadAvatar(file: File): Observable<UserProfile> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<UserProfile>(`${this.baseUrl}/avatar`, formData);
  }

  changePassword(payload: ChangePasswordRequest): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.baseUrl}/password`, payload);
  }

  getNotifications(isRead?: boolean, page = 1, pageSize = 20): Observable<PagedNotificationsResponse> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (isRead !== undefined) {
      params = params.set('isRead', isRead);
    }
    return this.http.get<PagedNotificationsResponse>(`${this.baseUrl}/notifications`, { params });
  }

  getUnreadNotificationCount(): Observable<{ unreadCount: number }> {
    return this.http.get<{ unreadCount: number }>(`${this.baseUrl}/notifications/unread-count`);
  }

  getNotificationById(id: number): Observable<NotificationItem> {
    return this.http.get<NotificationItem>(`${this.baseUrl}/notifications/${id}`);
  }

  markNotificationRead(id: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/notifications/${id}/read`, {});
  }

  markAllNotificationsRead(): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/notifications/read-all`, {});
  }

  deleteNotification(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/notifications/${id}`);
  }

  deleteReadNotifications(): Observable<{ deletedCount: number }> {
    return this.http.delete<{ deletedCount: number }>(`${this.baseUrl}/notifications/read`);
  }
}
