export type VisibilityMode = 'PRIVATE' | 'PUBLIC';
export type AnswerVisibilityMode = 'NONE' | 'WITH_ANSWERS';

export interface FolderNode {
  id: number;
  parentId: number | null;
  level: number;
  subjectId: number | null;
  subjectName: string | null;
  gradeLevelId: number | null;
  gradeLevelName: string | null;
  name: string;
  sortOrder: number;
  examCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface FolderDetail {
  id: number;
  parentId: number | null;
  level: number;
  name: string;
  folderPath: string;
  subjectName: string | null;
  gradeLevelName: string | null;
  sortOrder: number;
  subfolderCount: number;
  directExamCount: number;
  totalExamCount: number;
  publicExamCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface LecturerExamSummary {
  id: number;
  folderId: number;
  folderPath: string;
  subjectName: string;
  gradeLevelName: string;
  title: string;
  materialType: string;
  defaultPaperSize: string;
  visibility: VisibilityMode;
  answerVisibility: AnswerVisibilityMode;
  hasAnswerKey: boolean;
  isModeratedHidden?: boolean;
  moderationReason?: string | null;
  questionCount: number;
  shareSlug: string | null;
  pdfDownloadCount: number;
  onlineAttemptCount: number;
  updatedAt: string;
}

export interface PagedResponse<T> {
  items: T[];
  pagination: {
    page: number;
    pageSize: number;
    totalItems: number;
    totalPages: number;
  };
}

export interface LecturerQuestionOption {
  id: number;
  optionOrder: number;
  optionLabel: string;
  content: string;
  isCorrect: boolean;
}

export interface LecturerExamQuestion {
  id: number;
  questionOrder: number;
  questionType: string;
  content: string;
  explanation: string | null;
  options: LecturerQuestionOption[];
}

export interface LecturerExamDetail {
  id: number;
  folderId: number;
  folderPath: string;
  title: string;
  materialType: string;
  rawSourceText: string | null;
  defaultPaperSize: string;
  headerTemplateId: number | null;
  printLayoutPresetId: number | null;
  visibility: VisibilityMode;
  answerVisibility: AnswerVisibilityMode;
  hasAnswerKey: boolean;
  isModeratedHidden?: boolean;
  moderationReason?: string | null;
  questionCount: number;
  shareSlug: string | null;
  pdfDownloadCount: number;
  onlineAttemptCount: number;
  updatedAt: string;
  questions: LecturerExamQuestion[];
}

export interface ExamCollectionSummary {
  id: number;
  subjectId: number | null;
  subjectName: string;
  gradeLevelId: number | null;
  gradeLevelName: string;
  title: string;
  description: string | null;
  visibility: VisibilityMode;
  shareSlug: string | null;
  examCount: number;
  updatedAt: string;
}

export interface ExamCollectionDetail extends ExamCollectionSummary {
  exams: LecturerExamSummary[];
}

export interface TrashItemDto {
  id: number;
  itemType: 'FOLDER' | 'EXAM' | 'COLLECTION';
  name: string;
  deletedAt: string;
  daysLeft: number;
}

export interface PublicExamStat {
  id: number;
  title: string;
  answerVisibility: AnswerVisibilityMode;
  pdfDownloadCount: number;
  onlineAttemptCount: number;
  averageScore: number;
}

export interface QuestionAnalytics {
  questionId: number;
  questionOrder: number;
  content: string;
  totalAnswers: number;
  wrongCount: number;
  wrongRate: number;
}

export interface LecturerErrorReport {
  id: number;
  examId: number | null;
  examTitle: string;
  questionId: number | null;
  questionLabel: string;
  reporterName: string;
  category: string;
  description: string;
  status: 'PENDING' | 'RESOLVED' | 'DISMISSED';
  handlerNote: string | null;
  createdAt: string;
}
