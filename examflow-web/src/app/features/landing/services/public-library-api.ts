import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';

export interface PublicExamSummary {
  id: number;
  title: string;
  materialType: string;
  defaultPaperSize: string;
  answerVisibility: string;
  hasAnswerKey: boolean;
  questionCount: number;
  subjectId: number;
  subjectName: string;
  gradeLevelId: number | null;
  gradeLevelName: string | null;
  lecturerId: number;
  lecturerName: string;
  updatedAt: string;
}

export interface PublicCollectionSummary {
  id: number;
  title: string;
  description: string | null;
  subjectId: number | null;
  subjectName: string | null;
  gradeLevelId: number | null;
  gradeLevelName: string | null;
  examCount: number;
  updatedAt: string;
}

export interface PublicQuestionOption {
  id: number;
  label: string;
  content: string;
}

export interface PublicQuestion {
  id: number;
  order: number;
  questionType: string;
  content: string;
  options: PublicQuestionOption[];
}

export interface PublicExamDetail {
  exam: PublicExamSummary;
  questions: PublicQuestion[];
}

export interface PublicCollectionDetail {
  collection: PublicCollectionSummary;
  exams: PublicExamSummary[];
}

export interface PublicPagedResult<T> {
  items: T[];
  pagination: {
    page: number;
    pageSize: number;
    totalItems: number;
    totalPages: number;
  };
}

@Injectable({ providedIn: 'root' })
export class PublicLibraryApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/public/library`;

  getExams(filters?: {
    q?: string;
    subjectId?: number | null;
    gradeLevelId?: number | null;
    page?: number;
    pageSize?: number;
  }): Observable<PublicPagedResult<PublicExamSummary>> {
    let params = new HttpParams()
      .set('page', filters?.page ?? 1)
      .set('pageSize', filters?.pageSize ?? 24);
    if (filters?.q?.trim()) params = params.set('q', filters.q.trim());
    if (filters?.subjectId) params = params.set('subjectId', filters.subjectId);
    if (filters?.gradeLevelId) params = params.set('gradeLevelId', filters.gradeLevelId);
    return this.http.get<PublicPagedResult<PublicExamSummary>>(`${this.baseUrl}/exams`, { params });
  }

  getCollections(filters?: {
    q?: string;
    subjectId?: number | null;
    gradeLevelId?: number | null;
    page?: number;
    pageSize?: number;
  }): Observable<PublicPagedResult<PublicCollectionSummary>> {
    let params = new HttpParams()
      .set('page', filters?.page ?? 1)
      .set('pageSize', filters?.pageSize ?? 24);
    if (filters?.q?.trim()) params = params.set('q', filters.q.trim());
    if (filters?.subjectId) params = params.set('subjectId', filters.subjectId);
    if (filters?.gradeLevelId) params = params.set('gradeLevelId', filters.gradeLevelId);
    return this.http.get<PublicPagedResult<PublicCollectionSummary>>(`${this.baseUrl}/collections`, { params });
  }

  getExamDetail(id: number): Observable<PublicExamDetail> {
    return this.http.get<PublicExamDetail>(`${this.baseUrl}/exams/${id}`);
  }

  getCollectionDetail(id: number): Observable<PublicCollectionDetail> {
    return this.http.get<PublicCollectionDetail>(`${this.baseUrl}/collections/${id}`);
  }
}
