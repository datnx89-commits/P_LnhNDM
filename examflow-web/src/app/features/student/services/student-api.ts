import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment';

export interface Page<T> {
  items: T[];
  pagination: { page: number; pageSize: number; totalItems: number; totalPages: number };
  meta?: { subjects: { id: number; name: string }[]; gradeLevels: { id: number; name: string }[] };
}

export interface ExamSummary {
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
  isBookmarked: boolean;
  myAttemptCount: number;
  updatedAt: string;
}

export interface CollectionSummary {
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

export interface Question {
  id: number;
  order: number;
  questionType: string;
  content: string;
  options: { id: number; label: string; content: string }[];
}
export interface ExamDetail { exam: ExamSummary; questions: Question[] }
export interface CollectionDetail { collection: CollectionSummary; exams: ExamSummary[] }
export interface AnswerInput { questionId: number; selectedOptionIds: number[] }
export interface StartedAttempt {
  attemptId: number;
  examId: number;
  startedAt: string;
  questions: Question[];
}
export interface AttemptDraft extends StartedAttempt { answers: AnswerInput[] }
export interface Submission {
  attemptId: number;
  examId: number;
  attemptMode: string;
  status: string;
  totalQuestions: number;
  correctCount: number | null;
  scorePercentage: number | null;
  submittedAt: string;
  questions: {
    questionId: number;
    selectedOptionIds: number[];
    isCorrect: boolean | null;
    correctOptionIds: number[] | null;
    explanation: string | null;
  }[];
}
export interface AttemptSummary {
  attemptId: number;
  examId: number;
  examTitle: string;
  attemptMode: string;
  status: string;
  totalQuestions: number;
  correctCount: number | null;
  scorePercentage: number | null;
  startedAt: string;
  submittedAt: string | null;
}
export interface AttemptDetail {
  attempt: AttemptSummary;
  questionOrder: number[];
  answers: { questionId: number; selectedOptionIds: number[]; isCorrect: boolean | null }[];
}
export interface Dashboard {
  completedAttempts: number;
  averageScore: number | null;
  recentAttempts: AttemptSummary[];
  recentBookmarks: ExamSummary[];
}
export interface SubjectStats {
  subjectId: number;
  subjectName: string;
  gradedAttempts: number;
  correctAnswers: number;
  totalQuestions: number;
  correctRate: number;
  averageScore: number;
}
export interface AnswerKey {
  examId: number;
  answers: { questionId: number; correctOptionIds: number[]; explanation: string | null }[];
}
export interface ErrorReport {
  id: number;
  examId: number | null;
  questionId: number | null;
  reportScope: string;
  category: string;
  description: string;
  status: string;
  createdAt: string;
  handlerNote: string | null;
  examTitle: string | null;
}
export const REPORT_CATEGORIES = [
  { value: 'WRONG_ANSWER', label: 'Sai đáp án' },
  { value: 'DISPLAY_ERROR', label: 'Lỗi hiển thị' },
  { value: 'MISSING_DATA', label: 'Thiếu dữ kiện' },
  { value: 'POLICY_VIOLATION', label: 'Vi phạm quy định' },
  { value: 'SYSTEM_BUG', label: 'Lỗi kỹ thuật hệ thống' },
] as const;
export interface LibraryQuery {
  q?: string;
  subjectId?: number | null;
  gradeLevelId?: number | null;
  hasAnswerKey?: boolean;
  page?: number;
  pageSize?: number;
  sort?: string;
}

@Injectable({ providedIn: 'root' })
export class StudentApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/student`;

  private params(query: Record<string, string | number | boolean | null | undefined>): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return params;
  }

  dashboard() { return this.http.get<Dashboard>(`${this.base}/dashboard`); }
  exams(query: LibraryQuery = {}) {
    return this.http.get<Page<ExamSummary>>(`${this.base}/library/exams`, {
      params: this.params({ ...query }),
    });
  }
  collections(query: LibraryQuery = {}) {
    return this.http.get<Page<CollectionSummary>>(`${this.base}/library/collections`, {
      params: this.params({ ...query }),
    });
  }
  collection(id: number) {
    return this.http.get<CollectionDetail>(`${this.base}/library/collections/${id}`);
  }
  exam(id: number) { return this.http.get<ExamDetail>(`${this.base}/library/exams/${id}`); }
  pdf(id: number, paperSize: string, shuffleQuestions: boolean) {
    return this.http.post(`${this.base}/library/exams/${id}/export-pdf`,
      { paperSize, shuffleQuestions }, { responseType: 'blob' });
  }
  answerKey(id: number) {
    return this.http.get<AnswerKey>(`${this.base}/library/exams/${id}/answer-key`);
  }
  offlineCheck(id: number, answers: AnswerInput[], key: string) {
    return this.http.post<Submission>(`${this.base}/library/exams/${id}/offline-check`,
      { answers }, { headers: { 'Idempotency-Key': key } });
  }
  startAttempt(examId: number, shuffleQuestions: boolean) {
    return this.http.post<StartedAttempt>(`${this.base}/attempts`, { examId, shuffleQuestions });
  }
  draft(id: number) {
    return this.http.get<AttemptDraft>(`${this.base}/attempts/${id}/draft`);
  }
  saveDraft(id: number, answers: AnswerInput[]) {
    return this.http.put<void>(`${this.base}/attempts/${id}/draft`, { answers });
  }
  submitAttempt(id: number, answers: AnswerInput[], key: string) {
    return this.http.post<Submission>(`${this.base}/attempts/${id}/submit`,
      { answers }, { headers: { 'Idempotency-Key': key } });
  }
  attempts(query: { subjectId?: number; mode?: string; q?: string; from?: string; to?: string; page?: number; pageSize?: number } = {}) {
    return this.http.get<Page<AttemptSummary>>(`${this.base}/attempts`, {
      params: this.params(query),
    });
  }
  attempt(id: number) { return this.http.get<AttemptDetail>(`${this.base}/attempts/${id}`); }
  resultPdf(id: number) { return this.http.get(`${this.base}/attempts/${id}/result-pdf`, { responseType: 'blob' }); }
  inProgress() { return this.http.get<AttemptSummary[]>(`${this.base}/attempts/in-progress`); }
  bookmarks(page = 1, q = '') {
    return this.http.get<Page<ExamSummary>>(`${this.base}/bookmarks`, {
      params: this.params({ page, q }),
    });
  }
  addBookmark(id: number) { return this.http.put<void>(`${this.base}/bookmarks/${id}`, {}); }
  removeBookmark(id: number) { return this.http.delete<void>(`${this.base}/bookmarks/${id}`); }
  stats(query: { from?: string; to?: string } = {}) {
    return this.http.get<SubjectStats[]>(`${this.base}/stats/by-subject`, { params: this.params(query) });
  }
  reports() { return this.http.get<ErrorReport[]>(`${this.base}/error-reports`); }
  withdrawReport(id: number) { return this.http.delete<void>(`${this.base}/error-reports/${id}`); }
  report(input: {
    reportScope: string;
    category: string;
    description: string;
    examId?: number;
    questionId?: number;
  }) { return this.http.post<ErrorReport>(`${this.base}/error-reports`, input); }
}
