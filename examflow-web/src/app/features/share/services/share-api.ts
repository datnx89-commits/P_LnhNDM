import { HttpClient, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '@env/environment';
import { Observable } from 'rxjs';

export interface SharedCollectionExamItem {
  examId: number;
  title: string;
  questionCount: number;
  answerVisibility: 'NONE' | 'WITH_ANSWERS';
  hasAnswerKey: boolean;
  itemOrder: number;
}

export interface ShareResolveResponse {
  resourceType: 'EXAM' | 'COLLECTION';
  shareSlug: string;
  resourceId: number;
  title: string;
  description?: string | null;
  subjectName?: string | null;
  gradeLevelName?: string | null;
  lecturerName: string;
  answerVisibility?: 'NONE' | 'WITH_ANSWERS' | null;
  hasAnswerKey: boolean;
  questionCount: number;
  exams: SharedCollectionExamItem[];
}

@Injectable({ providedIn: 'root' })
export class ShareApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/share`;

  resolveSlug(slug: string): Observable<ShareResolveResponse> {
    return this.http.get<ShareResolveResponse>(`${this.baseUrl}/${encodeURIComponent(slug)}`);
  }

  exportPublicExamPdf(slug: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/${encodeURIComponent(slug)}/pdf`, {
      observe: 'response',
      responseType: 'blob',
    });
  }

  exportShareQrPng(slug: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/${encodeURIComponent(slug)}/qr-png`, {
      params: { origin: window.location.origin },
      observe: 'response',
      responseType: 'blob',
    });
  }
}
