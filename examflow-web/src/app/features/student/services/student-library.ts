import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { SessionService } from '@core/services/session';
import { environment } from '@env/environment';
import { Observable } from 'rxjs';
import {
  CreateStudentErrorReportPayload,
  PagedResponse,
  StudentCollectionDetail,
  StudentCollectionSummary,
  StudentErrorReportApiItem,
  StudentLibraryExamDetail,
  StudentLibraryExamFilter,
  StudentLibraryExamSummary,
} from '../models/student-api.model';

@Injectable({ providedIn: 'root' })
export class StudentLibraryApiService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(SessionService);
  private readonly baseUrl = `${environment.apiBaseUrl}/student`;

  searchExams(filter: StudentLibraryExamFilter): Observable<PagedResponse<StudentLibraryExamSummary>> {
    let params = new HttpParams()
      .set('page', String(filter.page ?? 1))
      .set('pageSize', String(filter.pageSize ?? 20));

    if (filter.subjectId) params = params.set('subjectId', String(filter.subjectId));
    if (filter.gradeLevelId) params = params.set('gradeLevelId', String(filter.gradeLevelId));
    if (filter.hasAnswerKey !== null && filter.hasAnswerKey !== undefined) {
      params = params.set('hasAnswerKey', String(filter.hasAnswerKey));
    }
    if (filter.q?.trim()) params = params.set('q', filter.q.trim());
    if (filter.lecturerName?.trim()) params = params.set('lecturerName', filter.lecturerName.trim());
    if (filter.sort) params = params.set('sort', filter.sort);

    return this.http.get<PagedResponse<StudentLibraryExamSummary>>(`${this.baseUrl}/library/exams`, {
      params,
      headers: this.buildHeaders(),
    });
  }

  getExamDetail(examId: number): Observable<StudentLibraryExamDetail> {
    return this.http.get<StudentLibraryExamDetail>(`${this.baseUrl}/library/exams/${examId}`, {
      headers: this.buildHeaders(),
    });
  }

  searchCollections(
    subjectId?: number | null,
    gradeLevelId?: number | null,
    q?: string | null,
    page = 1,
    pageSize = 20,
  ): Observable<PagedResponse<StudentCollectionSummary>> {
    let params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
    if (subjectId) params = params.set('subjectId', String(subjectId));
    if (gradeLevelId) params = params.set('gradeLevelId', String(gradeLevelId));
    if (q?.trim()) params = params.set('q', q.trim());

    return this.http.get<PagedResponse<StudentCollectionSummary>>(
      `${this.baseUrl}/library/collections`,
      { params, headers: this.buildHeaders() },
    );
  }

  getCollectionDetail(collectionId: number): Observable<StudentCollectionDetail> {
    return this.http.get<StudentCollectionDetail>(
      `${this.baseUrl}/library/collections/${collectionId}`,
      { headers: this.buildHeaders() },
    );
  }

  getBookmarks(
    subjectId?: number | null,
    page = 1,
    pageSize = 20,
  ): Observable<PagedResponse<StudentLibraryExamSummary>> {
    let params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
    if (subjectId) params = params.set('subjectId', String(subjectId));

    return this.http.get<PagedResponse<StudentLibraryExamSummary>>(`${this.baseUrl}/bookmarks`, {
      params,
      headers: this.buildHeaders(),
    });
  }

  addBookmark(examId: number): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/bookmarks/${examId}`, null, {
      headers: this.buildHeaders(),
    });
  }

  removeBookmark(examId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/bookmarks/${examId}`, {
      headers: this.buildHeaders(),
    });
  }

  getMyReports(
    status?: string | null,
    page = 1,
    pageSize = 20,
  ): Observable<PagedResponse<StudentErrorReportApiItem>> {
    let params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
    if (status?.trim()) params = params.set('status', status.trim());

    return this.http.get<PagedResponse<StudentErrorReportApiItem>>(`${this.baseUrl}/error-reports`, {
      params,
      headers: this.buildHeaders(),
    });
  }

  submitErrorReport(payload: CreateStudentErrorReportPayload): Observable<StudentErrorReportApiItem> {
    return this.http.post<StudentErrorReportApiItem>(`${this.baseUrl}/error-reports`, payload, {
      headers: this.buildHeaders(),
    });
  }

  private buildHeaders(): HttpHeaders {
    const rawId = this.session.user()?.id;
    const numericId = rawId && /^\d+$/.test(rawId) ? rawId : '3';
    return new HttpHeaders({ 'X-Student-Id': numericId });
  }
}
