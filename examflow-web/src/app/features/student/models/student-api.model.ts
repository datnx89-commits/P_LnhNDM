export interface PaginationMetadata {
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

export interface PagedResponse<T> {
  items: T[];
  pagination: PaginationMetadata;
  meta?: Record<string, unknown> | null;
}

export interface StudentLibraryExamFilter {
  subjectId?: number | null;
  gradeLevelId?: number | null;
  hasAnswerKey?: boolean | null;
  q?: string | null;
  lecturerName?: string | null;
  page?: number;
  pageSize?: number;
  sort?: string;
}

export interface StudentLibraryExamSummary {
  id: number;
  title: string;
  materialType: string;
  defaultPaperSize: string;
  answerVisibility: string;
  hasAnswerKey: boolean;
  questionCount: number;
  shareSlug?: string | null;
  pdfDownloadCount: number;
  onlineAttemptCount: number;
  lecturerId: number;
  lecturerName: string;
  subjectId: number;
  subjectName: string;
  gradeLevelId?: number | null;
  gradeLevelName?: string | null;
  isBookmarked: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface StudentQuestionOptionPreview {
  id: number;
  optionOrder: number;
  label: string;
  content: string;
}

export interface StudentExamQuestionPreview {
  id: number;
  number: number;
  questionType: string;
  content: string;
  options: StudentQuestionOptionPreview[];
}

export interface StudentLibraryExamDetail extends StudentLibraryExamSummary {
  studentAttemptCount: number;
  questions: StudentExamQuestionPreview[];
}

export interface StudentCollectionSummary {
  id: number;
  title: string;
  description?: string | null;
  lecturerId: number;
  lecturerName: string;
  subjectId?: number | null;
  subjectName: string;
  gradeLevelId?: number | null;
  gradeLevelName?: string | null;
  examCount: number;
  updatedAt: string;
}

export interface StudentCollectionDetail extends StudentCollectionSummary {
  exams: StudentLibraryExamSummary[];
}

export interface StudentErrorReportApiItem {
  id: number;
  examId?: number | null;
  examTitle?: string | null;
  questionId?: number | null;
  questionOrder?: number | null;
  reportScope: string;
  category: string;
  description: string;
  status: string;
  handlerNote?: string | null;
  resolvedAt?: string | null;
  createdAt: string;
}

export interface CreateStudentErrorReportPayload {
  examId?: number | null;
  questionId?: number | null;
  reportScope: 'EXAM_CONTENT' | 'VIOLATION_OR_SYSTEM';
  category: string;
  description: string;
}
