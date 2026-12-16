import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '@env/environment';
import { Observable } from 'rxjs';
import {
  AnswerSheetExamOption,
  ApiHeaderTemplate,
  ApiMaterialType,
  ApiPaperSize,
  ApiPrintLayoutPreset,
  ApiQuestionType,
  ExamAuthoringResponse,
  ExamAuthoringSummary,
  ExamQualityCheckResponse,
  ExportAnswerSheetPdfRequest,
  ExportExamPdfRequest,
  FolderTreeNode,
  NormalizeTextResponse,
  ParsePreviewResponse,
  QuestionItem,
  SaveExamRequest,
  SaveHeaderTemplateRequest,
  SavePrintLayoutPresetRequest,
  SaveQuestionRequest,
  ShareExamResponse,
  ShareLinkItem,
  SyntaxRulesResponse,
  TemplateUsageItem,
  VariantBalanceReport,
  VariantPreviewItem,
  VariantPreviewRequest,
} from '../models/authoring.model';

@Injectable({ providedIn: 'root' })
export class LecturerAuthoringApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/lecturer`;

  // ==================== EXAM AUTHORING (L-03) ====================

  getAuthoringFolders(): Observable<FolderTreeNode[]> {
    return this.http.get<FolderTreeNode[]>(`${this.baseUrl}/exams/authoring-folders`);
  }

  getExamDetail(examId: number): Observable<ExamAuthoringResponse> {
    return this.http.get<ExamAuthoringResponse>(`${this.baseUrl}/exams/${examId}/authoring`);
  }

  parsePreview(rawSourceText: string): Observable<ParsePreviewResponse> {
    return this.http.post<ParsePreviewResponse>(`${this.baseUrl}/exams/parse-preview`, { rawSourceText });
  }

  normalizeText(rawSourceText: string): Observable<NormalizeTextResponse> {
    return this.http.post<NormalizeTextResponse>(`${this.baseUrl}/exams/normalize-text`, { rawSourceText });
  }

  getSyntaxRules(): Observable<SyntaxRulesResponse> {
    return this.http.get<SyntaxRulesResponse>(`${this.baseUrl}/exams/syntax-rules`);
  }

  downloadSampleTemplate(format: 'txt' | 'docx', questionCount: number, includeExplanation: boolean): Observable<HttpResponse<Blob>> {
    const params = new HttpParams()
      .set('format', format)
      .set('questionCount', String(questionCount))
      .set('includeExplanation', String(includeExplanation));
    return this.http.get(`${this.baseUrl}/exams/sample-template`, { params, observe: 'response', responseType: 'blob' });
  }

  createExam(request: SaveExamRequest): Observable<ExamAuthoringResponse> {
    return this.http.post<ExamAuthoringResponse>(`${this.baseUrl}/exams`, request);
  }

  updateExam(examId: number, request: SaveExamRequest): Observable<ExamAuthoringResponse> {
    return this.http.put<ExamAuthoringResponse>(`${this.baseUrl}/exams/${examId}`, request);
  }

  updatePrintConfig(
    examId: number,
    request: { defaultPaperSize: ApiPaperSize; headerTemplateId: number | null; printLayoutPresetId: number | null },
  ): Observable<ExamAuthoringResponse> {
    return this.http.patch<ExamAuthoringResponse>(`${this.baseUrl}/exams/${examId}/print-config`, request);
  }

  syncRawText(examId: number): Observable<ExamAuthoringResponse> {
    return this.http.post<ExamAuthoringResponse>(`${this.baseUrl}/exams/${examId}/sync-raw-text`, {});
  }

  getAuthoringSummary(examId: number): Observable<ExamAuthoringSummary> {
    return this.http.get<ExamAuthoringSummary>(`${this.baseUrl}/exams/${examId}/authoring-summary`);
  }

  runQualityCheck(examId: number): Observable<ExamQualityCheckResponse> {
    return this.http.post<ExamQualityCheckResponse>(`${this.baseUrl}/exams/${examId}/quality-check`, {});
  }

  importExam(
    file: File,
    folderId: number,
    options?: { title?: string; materialType?: ApiMaterialType; defaultPaperSize?: ApiPaperSize; headerTemplateId?: number | null; printLayoutPresetId?: number | null },
  ): Observable<ExamAuthoringResponse> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('folderId', String(folderId));
    if (options?.title) formData.append('title', options.title);
    if (options?.materialType) formData.append('materialType', options.materialType);
    if (options?.defaultPaperSize) formData.append('defaultPaperSize', options.defaultPaperSize);
    if (options?.headerTemplateId) formData.append('headerTemplateId', String(options.headerTemplateId));
    if (options?.printLayoutPresetId) formData.append('printLayoutPresetId', String(options.printLayoutPresetId));
    return this.http.post<ExamAuthoringResponse>(`${this.baseUrl}/exams/import`, formData);
  }

  appendImportQuestions(examId: number, file: File): Observable<ExamAuthoringResponse> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ExamAuthoringResponse>(`${this.baseUrl}/exams/${examId}/append-import`, formData);
  }

  // ==================== QUESTION STUDIO (L-03B) ====================

  getExamQuestions(
    examId: number,
    filters?: { q?: string; type?: string; hasAnswer?: boolean | null; hasExplanation?: boolean | null },
  ): Observable<QuestionItem[]> {
    let params = new HttpParams();
    if (filters?.q?.trim()) params = params.set('q', filters.q.trim());
    if (filters?.type) params = params.set('type', filters.type);
    if (filters?.hasAnswer !== null && filters?.hasAnswer !== undefined) params = params.set('hasAnswer', String(filters.hasAnswer));
    if (filters?.hasExplanation !== null && filters?.hasExplanation !== undefined) params = params.set('hasExplanation', String(filters.hasExplanation));
    return this.http.get<QuestionItem[]>(`${this.baseUrl}/exams/${examId}/questions`, { params });
  }

  addQuestion(examId: number, request: SaveQuestionRequest): Observable<QuestionItem> {
    return this.http.post<QuestionItem>(`${this.baseUrl}/exams/${examId}/questions`, request);
  }

  updateQuestion(examId: number, questionId: number, request: SaveQuestionRequest): Observable<QuestionItem> {
    return this.http.put<QuestionItem>(`${this.baseUrl}/exams/${examId}/questions/${questionId}`, request);
  }

  deleteQuestion(examId: number, questionId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/exams/${examId}/questions/${questionId}`);
  }

  duplicateQuestion(examId: number, questionId: number): Observable<QuestionItem> {
    return this.http.post<QuestionItem>(`${this.baseUrl}/exams/${examId}/questions/${questionId}/duplicate`, {});
  }

  reorderQuestions(examId: number, orderedQuestionIds: number[]): Observable<QuestionItem[]> {
    return this.http.patch<QuestionItem[]>(`${this.baseUrl}/exams/${examId}/questions/reorder`, { orderedQuestionIds });
  }

  updateQuestionAnswerKey(examId: number, questionId: number, correctOptionIds: number[], explanation?: string | null): Observable<QuestionItem> {
    return this.http.patch<QuestionItem>(`${this.baseUrl}/exams/${examId}/questions/${questionId}/answer-key`, {
      correctOptionIds,
      explanation,
    });
  }

  updateQuestionType(examId: number, questionId: number, questionType: ApiQuestionType): Observable<QuestionItem> {
    return this.http.patch<QuestionItem>(`${this.baseUrl}/exams/${examId}/questions/${questionId}/type`, { questionType });
  }

  relabelAllOptions(examId: number): Observable<QuestionItem[]> {
    return this.http.post<QuestionItem[]>(`${this.baseUrl}/exams/${examId}/questions/relabel-options`, {});
  }

  bulkDeleteQuestions(examId: number, questionIds: number[]): Observable<{ deletedCount: number }> {
    return this.http.post<{ deletedCount: number }>(`${this.baseUrl}/exams/${examId}/questions/bulk-delete`, { questionIds });
  }

  // ==================== PUBLISH & VARIANT CENTER (L-03C) ====================

  previewVariants(examId: number, request: VariantPreviewRequest): Observable<VariantPreviewItem[]> {
    return this.http.post<VariantPreviewItem[]>(`${this.baseUrl}/exams/${examId}/preview-variants`, request);
  }

  getVariantBalanceReport(examId: number, request: VariantPreviewRequest): Observable<VariantBalanceReport[]> {
    return this.http.post<VariantBalanceReport[]>(`${this.baseUrl}/exams/${examId}/variant-balance-report`, request);
  }

  exportExamPdf(examId: number, request: ExportExamPdfRequest): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/exams/${examId}/export-pdf`, request, { observe: 'response', responseType: 'blob' });
  }

  exportAnswerKeyPdf(examId: number): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/exams/${examId}/export-answer-key-pdf`, {}, { observe: 'response', responseType: 'blob' });
  }

  exportMultiVariantKeyPdf(examId: number, request: VariantPreviewRequest): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/exams/${examId}/export-multi-variant-key-pdf`, request, { observe: 'response', responseType: 'blob' });
  }

  exportExamTxt(examId: number, includeAnswers: boolean): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/exams/${examId}/export-txt?includeAnswers=${includeAnswers}`, { observe: 'response', responseType: 'blob' });
  }

  exportExamDocx(examId: number, includeAnswers: boolean): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/exams/${examId}/export-docx?includeAnswers=${includeAnswers}`, { observe: 'response', responseType: 'blob' });
  }

  exportAnswerKeyCsv(examId: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/exams/${examId}/export-answer-key-csv`, { observe: 'response', responseType: 'blob' });
  }

  exportBundleZip(examId: number, request: ExportExamPdfRequest): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/exams/${examId}/export-bundle-zip`, request, { observe: 'response', responseType: 'blob' });
  }

  // ==================== SHARE LINKS & QR MANAGER (L-08) ====================

  getShareLinks(filters?: { q?: string; type?: string; visibility?: string; qrOnPrint?: boolean | null }): Observable<ShareLinkItem[]> {
    let params = new HttpParams();
    if (filters?.q?.trim()) params = params.set('q', filters.q.trim());
    if (filters?.type) params = params.set('type', filters.type);
    if (filters?.visibility) params = params.set('visibility', filters.visibility);
    if (filters?.qrOnPrint !== null && filters?.qrOnPrint !== undefined) params = params.set('qrOnPrint', String(filters.qrOnPrint));
    return this.http.get<ShareLinkItem[]>(`${this.baseUrl}/share-links`, { params });
  }

  configureShare(examId: number, qrEnabledOnPrint?: boolean): Observable<ShareExamResponse> {
    return this.http.post<ShareExamResponse>(`${this.baseUrl}/exams/${examId}/share`, { qrEnabledOnPrint });
  }

  regenerateShareSlug(examId: number): Observable<ShareExamResponse> {
    return this.http.post<ShareExamResponse>(`${this.baseUrl}/exams/${examId}/share/regenerate`, {});
  }

  revokeShare(examId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/exams/${examId}/share`);
  }

  toggleQrOnPrint(examId: number, qrEnabledOnPrint: boolean): Observable<ShareExamResponse> {
    return this.http.patch<ShareExamResponse>(`${this.baseUrl}/exams/${examId}/share/qr-print`, { qrEnabledOnPrint });
  }

  exportShareQrPng(examId: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/exams/${examId}/share/qr-png`, { observe: 'response', responseType: 'blob' });
  }

  exportShareQrPosterPdf(examId: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/exams/${examId}/share/qr-poster-pdf`, { observe: 'response', responseType: 'blob' });
  }

  // ==================== PRINT TEMPLATES & OMR (L-06, L-07) ====================

  getHeaderTemplates(q?: string): Observable<ApiHeaderTemplate[]> {
    const params = q?.trim() ? new HttpParams().set('q', q.trim()) : undefined;
    return this.http.get<ApiHeaderTemplate[]>(`${this.baseUrl}/header-templates`, { params });
  }

  createHeaderTemplate(request: SaveHeaderTemplateRequest): Observable<ApiHeaderTemplate> {
    return this.http.post<ApiHeaderTemplate>(`${this.baseUrl}/header-templates`, request);
  }

  updateHeaderTemplate(id: number, request: SaveHeaderTemplateRequest): Observable<ApiHeaderTemplate> {
    return this.http.put<ApiHeaderTemplate>(`${this.baseUrl}/header-templates/${id}`, request);
  }

  setDefaultHeaderTemplate(id: number): Observable<ApiHeaderTemplate> {
    return this.http.patch<ApiHeaderTemplate>(`${this.baseUrl}/header-templates/${id}/default`, {});
  }

  cloneHeaderTemplate(id: number): Observable<ApiHeaderTemplate> {
    return this.http.post<ApiHeaderTemplate>(`${this.baseUrl}/header-templates/${id}/clone`, {});
  }

  getHeaderTemplateUsage(id: number): Observable<TemplateUsageItem[]> {
    return this.http.get<TemplateUsageItem[]>(`${this.baseUrl}/header-templates/${id}/usage`);
  }

  deleteHeaderTemplate(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/header-templates/${id}`);
  }

  getPrintLayoutPresets(filters?: { q?: string; paperSize?: string; columnCount?: number | null }): Observable<ApiPrintLayoutPreset[]> {
    let params = new HttpParams();
    if (filters?.q?.trim()) params = params.set('q', filters.q.trim());
    if (filters?.paperSize) params = params.set('paperSize', filters.paperSize);
    if (filters?.columnCount) params = params.set('columnCount', String(filters.columnCount));
    return this.http.get<ApiPrintLayoutPreset[]>(`${this.baseUrl}/print-layout-presets`, { params });
  }

  createPrintLayoutPreset(request: SavePrintLayoutPresetRequest): Observable<ApiPrintLayoutPreset> {
    return this.http.post<ApiPrintLayoutPreset>(`${this.baseUrl}/print-layout-presets`, request);
  }

  updatePrintLayoutPreset(id: number, request: SavePrintLayoutPresetRequest): Observable<ApiPrintLayoutPreset> {
    return this.http.put<ApiPrintLayoutPreset>(`${this.baseUrl}/print-layout-presets/${id}`, request);
  }

  setDefaultPrintLayoutPreset(id: number): Observable<ApiPrintLayoutPreset> {
    return this.http.patch<ApiPrintLayoutPreset>(`${this.baseUrl}/print-layout-presets/${id}/default`, {});
  }

  clonePrintLayoutPreset(id: number): Observable<ApiPrintLayoutPreset> {
    return this.http.post<ApiPrintLayoutPreset>(`${this.baseUrl}/print-layout-presets/${id}/clone`, {});
  }

  getPrintLayoutPresetUsage(id: number): Observable<TemplateUsageItem[]> {
    return this.http.get<TemplateUsageItem[]>(`${this.baseUrl}/print-layout-presets/${id}/usage`);
  }

  previewPrintLayoutPresetPdf(id: number, headerTemplateId?: number | null): Observable<HttpResponse<Blob>> {
    const params = headerTemplateId ? new HttpParams().set('headerTemplateId', String(headerTemplateId)) : undefined;
    return this.http.post(`${this.baseUrl}/print-layout-presets/${id}/preview-pdf`, {}, { params, observe: 'response', responseType: 'blob' });
  }

  deletePrintLayoutPreset(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/print-layout-presets/${id}`);
  }

  getAnswerSheetExams(): Observable<AnswerSheetExamOption[]> {
    return this.http.get<AnswerSheetExamOption[]>(`${this.baseUrl}/answer-sheets/exams`);
  }

  exportAnswerSheetPdf(request: ExportAnswerSheetPdfRequest): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/answer-sheets/export-pdf`, request, { observe: 'response', responseType: 'blob' });
  }

  exportAnswerSheetKeyPdf(request: { examId: number; paperSize: ApiPaperSize; headerTemplateId: number | null; showIdBoxes: boolean }): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/answer-sheets/export-key-pdf`, request, { observe: 'response', responseType: 'blob' });
  }

  exportAnswerSheetBatchPdf(request: { questionCount: number; paperSize: ApiPaperSize; headerTemplateId: number | null; showIdBoxes: boolean; variantCount: number }): Observable<HttpResponse<Blob>> {
    return this.http.post(`${this.baseUrl}/answer-sheets/export-batch-pdf`, request, { observe: 'response', responseType: 'blob' });
  }

  exportAnswerSheetKeyCsv(examId: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/answer-sheets/exams/${examId}/key-csv`, { observe: 'response', responseType: 'blob' });
  }

  triggerDownload(res: HttpResponse<Blob>, fallbackFileName: string): void {
    if (!res.body) return;
    const url = URL.createObjectURL(res.body);
    const a = document.createElement('a');
    a.href = url;
    a.download = fallbackFileName;
    a.click();
    URL.revokeObjectURL(url);
  }
}
