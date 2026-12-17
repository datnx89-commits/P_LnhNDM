import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  AdminAuditLog,
  AdminAuditLogMeta,
  AdminConvertCategoryRequest,
  AdminConvertedCategory,
  AdminCreateGradeLevelRequest,
  AdminCreateSubjectRequest,
  AdminCreateUserRequest,
  AdminDashboard,
  AdminErrorReport,
  AdminGradeLevel,
  AdminModerateExamRequest,
  AdminModerationExamReview,
  AdminPublicExam,
  AdminReportExamReview,
  AdminResolveErrorReportRequest,
  AdminSubject,
  AdminUpdateGradeLevelRequest,
  AdminUpdateSubjectRequest,
  AdminUpdateUserRequest,
  AdminUpdateUserStatusRequest,
  AdminUser,
  PagedResponse,
} from '../models/admin.model';

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/admin`;

  getDashboard(): Observable<AdminDashboard> {
    return this.http.get<AdminDashboard>(`${this.baseUrl}/dashboard`);
  }

  getUsers(query: {
    role?: string;
    status?: string;
    q?: string;
    page?: number;
    pageSize?: number;
    sort?: string;
  }): Observable<PagedResponse<AdminUser>> {
    const params = this.buildParams(query);
    return this.http.get<PagedResponse<AdminUser>>(`${this.baseUrl}/users`, { params });
  }

  createUser(payload: AdminCreateUserRequest): Observable<AdminUser> {
    return this.http.post<AdminUser>(`${this.baseUrl}/users`, payload);
  }

  updateUser(id: number, payload: AdminUpdateUserRequest): Observable<AdminUser> {
    return this.http.patch<AdminUser>(`${this.baseUrl}/users/${id}`, payload);
  }

  updateUserStatus(id: number, payload: AdminUpdateUserStatusRequest): Observable<AdminUser> {
    return this.http.patch<AdminUser>(`${this.baseUrl}/users/${id}/status`, payload);
  }

  deleteUser(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/users/${id}`);
  }

  getSubjects(query?: { q?: string; isHidden?: boolean }): Observable<AdminSubject[]> {
    const params = this.buildParams(query ?? {});
    return this.http.get<AdminSubject[]>(`${this.baseUrl}/subjects`, { params });
  }

  createSubject(payload: AdminCreateSubjectRequest): Observable<AdminSubject> {
    return this.http.post<AdminSubject>(`${this.baseUrl}/subjects`, payload);
  }

  updateSubject(id: number, payload: AdminUpdateSubjectRequest): Observable<AdminSubject> {
    return this.http.patch<AdminSubject>(`${this.baseUrl}/subjects/${id}`, payload);
  }

  getGradeLevels(query?: { q?: string; isHidden?: boolean }): Observable<AdminGradeLevel[]> {
    const params = this.buildParams(query ?? {});
    return this.http.get<AdminGradeLevel[]>(`${this.baseUrl}/grade-levels`, { params });
  }

  createGradeLevel(payload: AdminCreateGradeLevelRequest): Observable<AdminGradeLevel> {
    return this.http.post<AdminGradeLevel>(`${this.baseUrl}/grade-levels`, payload);
  }

  updateGradeLevel(id: number, payload: AdminUpdateGradeLevelRequest): Observable<AdminGradeLevel> {
    return this.http.patch<AdminGradeLevel>(`${this.baseUrl}/grade-levels/${id}`, payload);
  }

  convertCategory(payload: AdminConvertCategoryRequest): Observable<AdminConvertedCategory> {
    return this.http.post<AdminConvertedCategory>(`${this.baseUrl}/categories/convert`, payload);
  }

  getModerationExams(query: {
    isModeratedHidden?: boolean;
    status?: 'VISIBLE' | 'HIDDEN' | 'PENDING_REVIEW';
    subjectId?: number;
    q?: string;
    page?: number;
    pageSize?: number;
    sort?: string;
  }): Observable<PagedResponse<AdminPublicExam>> {
    const params = this.buildParams(query);
    return this.http.get<PagedResponse<AdminPublicExam>>(`${this.baseUrl}/moderation/exams`, {
      params,
    });
  }

  moderateExam(id: number, payload: AdminModerateExamRequest): Observable<AdminPublicExam> {
    return this.http.patch<AdminPublicExam>(`${this.baseUrl}/moderation/exams/${id}`, payload);
  }

  getModerationExamReview(id: number): Observable<AdminModerationExamReview> {
    return this.http.get<AdminModerationExamReview>(`${this.baseUrl}/moderation/exams/${id}/review`);
  }

  getErrorReports(query: {
    status?: string;
    category?: string;
    q?: string;
    page?: number;
    pageSize?: number;
    sort?: string;
  }): Observable<PagedResponse<AdminErrorReport>> {
    const params = this.buildParams(query);
    return this.http.get<PagedResponse<AdminErrorReport>>(`${this.baseUrl}/error-reports`, {
      params,
    });
  }

  resolveErrorReport(id: number, payload: AdminResolveErrorReportRequest): Observable<AdminErrorReport> {
    return this.http.patch<AdminErrorReport>(`${this.baseUrl}/error-reports/${id}`, payload);
  }

  getReportExamReview(reportId: number): Observable<AdminReportExamReview> {
    return this.http.get<AdminReportExamReview>(`${this.baseUrl}/error-reports/${reportId}/exam`);
  }

  getAuditLogs(query: {
    actorId?: number;
    action?: string;
    targetType?: string;
    q?: string;
    from?: string;
    to?: string;
    page?: number;
    pageSize?: number;
    sort?: string;
  }): Observable<PagedResponse<AdminAuditLog, AdminAuditLogMeta>> {
    const params = this.buildParams(query);
    return this.http.get<PagedResponse<AdminAuditLog, AdminAuditLogMeta>>(
      `${this.baseUrl}/audit-logs`,
      { params },
    );
  }

  private buildParams(query: Record<string, string | number | boolean | undefined | null>): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return params;
  }
}
