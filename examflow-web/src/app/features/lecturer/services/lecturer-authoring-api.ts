import { HttpClient, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '@env/environment';
import { Observable } from 'rxjs';
import {
  ApiHeaderTemplate,
  ApiMaterialType,
  ApiPaperSize,
  ApiPrintLayoutPreset,
  ExamAuthoringResponse,
  ExportAnswerSheetPdfRequest,
  ExportExamPdfRequest,
  FolderTreeNode,
  ParsePreviewResponse,
  SaveExamRequest,
  SaveHeaderTemplateRequest,
  SavePrintLayoutPresetRequest,
  ShareExamResponse,
} from '../models/authoring.model';

@Injectable({ providedIn: 'root' })
export class LecturerAuthoringApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/lecturer`;

  parsePreview(rawSourceText: string): Observable<ParsePreviewResponse> {
    return this.http.post<ParsePreviewResponse>(`${this.baseUrl}/exams/parse-preview`, {
      rawSourceText,
    });
  }

  createExam(request: SaveExamRequest): Observable<ExamAuthoringResponse> {
    return this.http.post<ExamAuthoringResponse>(`${this.baseUrl}/exams`, request);
  }

  updateExam(examId: number, request: SaveExamRequest): Observable<ExamAuthoringResponse> {
    return this.http.put<ExamAuthoringResponse>(`${this.baseUrl}/exams/${examId}`, request);
  }

  getExamDetail(examId: number): Observable<ExamAuthoringResponse> {
    return this.http.get<ExamAuthoringResponse>(`${this.baseUrl}/exams/${examId}/authoring`);
  }

  getAuthoringFolders(): Observable<FolderTreeNode[]> {
    return this.http.get<FolderTreeNode[]>(`${this.baseUrl}/exams/authoring-folders`);
  }

  importExam(
    file: File,
    folderId: number,
    options?: {
      title?: string;
      materialType?: ApiMaterialType;
      defaultPaperSize?: ApiPaperSize;
      headerTemplateId?: number | null;
      printLayoutPresetId?: number | null;
    },
  ): Observable<ExamAuthoringResponse> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('folderId', String(folderId));
    if (options?.title) formData.append('title', options.title);
    if (options?.materialType) formData.append('materialType', options.materialType);
    if (options?.defaultPaperSize) formData.append('defaultPaperSize', options.defaultPaperSize);
    if (options?.headerTemplateId) {
      formData.append('headerTemplateId', String(options.headerTemplateId));
    }
    if (options?.printLayoutPresetId) {
      formData.append('printLayoutPresetId', String(options.printLayoutPresetId));
    }
    return this.http.post<ExamAuthoringResponse>(`${this.baseUrl}/exams/import`, formData);
  }

  exportExamPdf(examId: number, request: ExportExamPdfRequest): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/exams/${examId}/export-pdf`, request, {
      observe: 'response',
      responseType: 'blob',
    });
  }

  configureShare(examId: number, qrEnabledOnPrint?: boolean): Observable<ShareExamResponse> {
    return this.http.post<ShareExamResponse>(`${this.baseUrl}/exams/${examId}/share`, {
      qrEnabledOnPrint,
    });
  }

  getHeaderTemplates(): Observable<ApiHeaderTemplate[]> {
    return this.http.get<ApiHeaderTemplate[]>(`${this.baseUrl}/header-templates`);
  }

  createHeaderTemplate(request: SaveHeaderTemplateRequest): Observable<ApiHeaderTemplate> {
    return this.http.post<ApiHeaderTemplate>(`${this.baseUrl}/header-templates`, request);
  }

  updateHeaderTemplate(
    id: number,
    request: SaveHeaderTemplateRequest,
  ): Observable<ApiHeaderTemplate> {
    return this.http.put<ApiHeaderTemplate>(`${this.baseUrl}/header-templates/${id}`, request);
  }

  deleteHeaderTemplate(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/header-templates/${id}`);
  }

  getPrintLayoutPresets(): Observable<ApiPrintLayoutPreset[]> {
    return this.http.get<ApiPrintLayoutPreset[]>(`${this.baseUrl}/print-layout-presets`);
  }

  createPrintLayoutPreset(request: SavePrintLayoutPresetRequest): Observable<ApiPrintLayoutPreset> {
    return this.http.post<ApiPrintLayoutPreset>(`${this.baseUrl}/print-layout-presets`, request);
  }

  updatePrintLayoutPreset(
    id: number,
    request: SavePrintLayoutPresetRequest,
  ): Observable<ApiPrintLayoutPreset> {
    return this.http.put<ApiPrintLayoutPreset>(
      `${this.baseUrl}/print-layout-presets/${id}`,
      request,
    );
  }

  deletePrintLayoutPreset(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/print-layout-presets/${id}`);
  }

  exportAnswerSheetPdf(request: ExportAnswerSheetPdfRequest): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/answer-sheets/export-pdf`, request, {
      observe: 'response',
      responseType: 'blob',
    });
  }

  getFolderTree(): Observable<FolderTreeNode[]> {
    return this.http.get<FolderTreeNode[]>(`${this.baseUrl}/folders/tree`);
  }
}
