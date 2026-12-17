import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  AnswerVisibilityMode,
  ExamCollectionDetail,
  ExamCollectionSummary,
  FolderDetail,
  FolderNode,
  LecturerErrorReport,
  LecturerExamDetail,
  LecturerExamSummary,
  PagedResponse,
  PublicExamStat,
  QuestionAnalytics,
  TrashItemDto,
  VisibilityMode,
} from '../models/lecturer-workspace.model';

@Injectable({ providedIn: 'root' })
export class LecturerWorkspaceApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/lecturer`;

  // --- Folders (UC23, UC24, UC28, UC29) ---
  getFolderTree(): Observable<FolderNode[]> {
    return this.http.get<FolderNode[]>(`${this.baseUrl}/folders/tree`);
  }

  getFolderDetail(id: number): Observable<FolderDetail> {
    return this.http.get<FolderDetail>(`${this.baseUrl}/folders/${id}`);
  }

  createFolder(payload: {
    parentId?: number | null;
    subjectId?: number | null;
    gradeLevelId?: number | null;
    name?: string | null;
    sortOrder?: number;
  }): Observable<FolderNode> {
    return this.http.post<FolderNode>(`${this.baseUrl}/folders`, payload);
  }

  updateFolder(
    id: number,
    payload: {
      name?: string;
      sortOrder?: number;
      parentId?: number;
      subjectId?: number;
      gradeLevelId?: number;
    },
  ): Observable<FolderNode> {
    return this.http.patch<FolderNode>(`${this.baseUrl}/folders/${id}`, payload);
  }

  updateFolderVisibility(id: number, visibility: VisibilityMode, answerVisibility: AnswerVisibilityMode): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/folders/${id}/visibility`, { visibility, answerVisibility });
  }

  deleteFolder(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/folders/${id}`);
  }

  // --- Exams (UC24–UC26, UC28–UC30) ---
  getExams(filters?: {
    folderId?: number | null;
    visibility?: string;
    q?: string;
    page?: number;
    pageSize?: number;
  }): Observable<PagedResponse<LecturerExamSummary>> {
    let params = new HttpParams()
      .set('page', filters?.page ?? 1)
      .set('pageSize', filters?.pageSize ?? 50);

    if (filters?.folderId) params = params.set('folderId', filters.folderId);
    if (filters?.visibility) params = params.set('visibility', filters.visibility);
    if (filters?.q?.trim()) params = params.set('q', filters.q.trim());

    return this.http.get<PagedResponse<LecturerExamSummary>>(`${this.baseUrl}/exams`, { params });
  }

  getExamDetail(id: number): Observable<LecturerExamDetail> {
    return this.http.get<LecturerExamDetail>(`${this.baseUrl}/exams/${id}`);
  }

  updateExam(
    id: number,
    payload: {
      title: string;
      folderId: number;
      materialType: string;
      rawSourceText: string | null;
      defaultPaperSize: string;
      headerTemplateId?: number | null;
      printLayoutPresetId?: number | null;
      questions: {
        questionOrder: number;
        questionType: string;
        content: string;
        explanation: string | null;
        options: {
          optionOrder: number;
          optionLabel: string;
          content: string;
          isCorrect: boolean;
        }[];
      }[];
    },
  ): Observable<unknown> {
    return this.http.put<unknown>(`${this.baseUrl}/exams/${id}`, payload);
  }

  moveExam(id: number, targetFolderId: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/exams/${id}/move`, { targetFolderId });
  }

  updateExamVisibility(id: number, visibility: VisibilityMode, answerVisibility: AnswerVisibilityMode): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/exams/${id}/visibility`, { visibility, answerVisibility });
  }

  cloneExam(id: number, payload?: { targetFolderId?: number; title?: string }): Observable<LecturerExamSummary> {
    return this.http.post<LecturerExamSummary>(`${this.baseUrl}/exams/${id}/clone`, payload ?? {});
  }

  requestExamReview(id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/exams/${id}/request-review`, {});
  }

  deleteExam(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/exams/${id}`);
  }

  bulkMoveExams(examIds: number[], targetFolderId: number): Observable<{ affectedCount: number }> {
    return this.http.patch<{ affectedCount: number }>(`${this.baseUrl}/exams/bulk-move`, { examIds, targetFolderId });
  }

  bulkUpdateExamsVisibility(
    examIds: number[],
    visibility: VisibilityMode,
    answerVisibility: AnswerVisibilityMode,
  ): Observable<{ affectedCount: number }> {
    return this.http.patch<{ affectedCount: number }>(`${this.baseUrl}/exams/bulk-visibility`, {
      examIds,
      visibility,
      answerVisibility,
    });
  }

  bulkDeleteExams(examIds: number[]): Observable<{ affectedCount: number }> {
    return this.http.post<{ affectedCount: number }>(`${this.baseUrl}/exams/bulk-delete`, { examIds });
  }

  getPublicStats(): Observable<PublicExamStat[]> {
    return this.http.get<PublicExamStat[]>(`${this.baseUrl}/exams/public-stats`);
  }

  getExamAnalytics(id: number): Observable<QuestionAnalytics[]> {
    return this.http.get<QuestionAnalytics[]>(`${this.baseUrl}/exams/${id}/analytics`);
  }

  // --- Collections (UC27, UC28) ---
  getCollections(): Observable<ExamCollectionSummary[]> {
    return this.http.get<ExamCollectionSummary[]>(`${this.baseUrl}/collections`);
  }

  getCollectionDetail(id: number): Observable<ExamCollectionDetail> {
    return this.http.get<ExamCollectionDetail>(`${this.baseUrl}/collections/${id}`);
  }

  createCollection(payload: {
    title: string;
    description?: string | null;
    subjectId?: number | null;
    gradeLevelId?: number | null;
    visibility: VisibilityMode;
    examIds: number[];
  }): Observable<ExamCollectionDetail> {
    return this.http.post<ExamCollectionDetail>(`${this.baseUrl}/collections`, payload);
  }

  updateCollection(
    id: number,
    payload: {
      title: string;
      description?: string | null;
      subjectId?: number | null;
      gradeLevelId?: number | null;
      visibility: VisibilityMode;
      examIds: number[];
    },
  ): Observable<ExamCollectionDetail> {
    return this.http.put<ExamCollectionDetail>(`${this.baseUrl}/collections/${id}`, payload);
  }

  shareCollection(id: number): Observable<{ shareSlug: string }> {
    return this.http.post<{ shareSlug: string }>(`${this.baseUrl}/collections/${id}/share`, {});
  }

  addExamToCollection(collectionId: number, examId: number): Observable<ExamCollectionDetail> {
    return this.http.post<ExamCollectionDetail>(`${this.baseUrl}/collections/${collectionId}/exams`, { examId });
  }

  removeExamFromCollection(collectionId: number, examId: number): Observable<ExamCollectionDetail> {
    return this.http.delete<ExamCollectionDetail>(`${this.baseUrl}/collections/${collectionId}/exams/${examId}`);
  }

  cloneCollection(id: number, title?: string): Observable<ExamCollectionDetail> {
    return this.http.post<ExamCollectionDetail>(`${this.baseUrl}/collections/${id}/clone`, title ? { title } : {});
  }

  deleteCollection(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/collections/${id}`);
  }

  // --- Trash (UC29) ---
  getTrash(type = 'ALL'): Observable<TrashItemDto[]> {
    const params = new HttpParams().set('type', type);
    return this.http.get<TrashItemDto[]>(`${this.baseUrl}/trash`, { params });
  }

  restoreTrashItem(type: string, id: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/trash/${type}/${id}/restore`, {});
  }

  restoreAllTrash(): Observable<{ affectedCount: number }> {
    return this.http.post<{ affectedCount: number }>(`${this.baseUrl}/trash/restore-all`, {});
  }

  permanentDeleteTrashItem(type: string, id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/trash/${type}/${id}`);
  }

  emptyTrash(): Observable<{ affectedCount: number }> {
    return this.http.delete<{ affectedCount: number }>(`${this.baseUrl}/trash/empty`);
  }

  // --- Error Reports (UC31, UC32) ---
  getErrorReports(status?: string, examId?: number): Observable<LecturerErrorReport[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    if (examId) params = params.set('examId', examId);
    return this.http.get<LecturerErrorReport[]>(`${this.baseUrl}/error-reports`, { params });
  }

  handleErrorReport(id: number, status: 'RESOLVED' | 'DISMISSED', handlerNote: string): Observable<LecturerErrorReport> {
    return this.http.patch<LecturerErrorReport>(`${this.baseUrl}/error-reports/${id}`, { status, handlerNote });
  }
}
