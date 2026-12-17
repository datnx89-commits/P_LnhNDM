import { HttpErrorResponse } from '@angular/common/http';
import { ApiProblemDetails } from '@core/models/session.model';

export type AdminUserRole = 'ADMIN' | 'LECTURER' | 'STUDENT';
export type AdminUserStatus = 'ACTIVE' | 'LOCKED' | 'PENDING_EMAIL';
export type AdminReportStatus = 'PENDING' | 'RESOLVED' | 'DISMISSED';

export interface AdminPagination {
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

export interface PagedResponse<T, TMeta = unknown> {
  items: T[];
  pagination: AdminPagination;
  meta?: TMeta;
}

export interface AdminSubjectDistribution {
  subjectId: number;
  name: string;
  examCount: number;
}

export interface AdminAuditLog {
  id: number;
  actorId: number;
  actorName: string;
  action: string;
  targetType: string;
  targetId: number;
  detailsJson: string | null;
  ipAddress: string | null;
  createdAt: string;
}

export interface AdminAuditLogMeta {
  actions: string[];
  targetTypes: string[];
}

export interface AdminDashboard {
  totalLecturers: number;
  totalStudents: number;
  totalUsers: number;
  totalExams: number;
  publicExams: number;
  pendingReports: number;
  subjectDistribution: AdminSubjectDistribution[];
  recentAuditLogs: AdminAuditLog[];
}

export interface AdminUser {
  id: number;
  email: string;
  fullName: string;
  phone: string | null;
  role: AdminUserRole;
  status: AdminUserStatus;
  tokenVersion: number;
  lockReason?: string | null;
  emailVerifiedAt?: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface AdminCreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: AdminUserRole;
  phone?: string | null;
}

export interface AdminUpdateUserRequest {
  fullName?: string;
  phone?: string | null;
  role?: AdminUserRole;
}

export interface AdminUpdateUserStatusRequest {
  status: 'ACTIVE' | 'LOCKED';
  reason?: string | null;
}

export interface AdminSubject {
  id: number;
  code: string | null;
  name: string;
  isHidden: boolean;
  folderCount: number;
  collectionCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface AdminCreateSubjectRequest {
  code?: string | null;
  name: string;
}

export interface AdminUpdateSubjectRequest {
  code?: string | null;
  clearCode?: boolean;
  name?: string;
  isHidden?: boolean;
}

export interface AdminGradeLevel {
  id: number;
  name: string;
  sortOrder: number;
  isHidden: boolean;
  folderCount: number;
  collectionCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface AdminCreateGradeLevelRequest {
  name: string;
  sortOrder?: number | null;
}

export interface AdminUpdateGradeLevelRequest {
  name?: string;
  sortOrder?: number;
  isHidden?: boolean;
}

export interface AdminConvertCategoryRequest {
  sourceType: 'SUBJECT' | 'GRADE';
  sourceId: number;
  targetType: 'SUBJECT' | 'GRADE';
  name: string;
  code?: string | null;
  sortOrder?: number | null;
}

export interface AdminConvertedCategory {
  categoryType: 'SUBJECT' | 'GRADE';
  subject: AdminSubject | null;
  gradeLevel: AdminGradeLevel | null;
}

export interface AdminPublicExam {
  id: number;
  title: string;
  lecturerId: number;
  lecturerName: string;
  subjectId: number | null;
  subjectName: string;
  gradeLevelId: number | null;
  gradeLevelName: string | null;
  materialType: string;
  answerVisibility: string;
  questionCount: number;
  pdfDownloadCount: number;
  onlineAttemptCount: number;
  isModeratedHidden: boolean;
  isPendingReview: boolean;
  moderationReason: string | null;
  moderatedBy: number | null;
  moderatedAt: string | null;
  createdAt: string;
}

export interface AdminModerateExamRequest {
  isModeratedHidden: boolean;
  moderationReason?: string | null;
}

export interface AdminModerationExamReview {
  id: number;
  title: string;
  materialType: string;
  rawSourceText: string | null;
  visibility: string;
  isModeratedHidden: boolean;
  isPendingReview: boolean;
  moderationReason: string | null;
  answerVisibility: string;
  hasAnswerKey: boolean;
  questions: AdminModerationQuestion[];
}

export interface AdminModerationQuestion {
  id: number;
  questionOrder: number;
  questionType: string;
  content: string;
  explanation: string | null;
  options: AdminModerationOption[];
}

export interface AdminModerationOption {
  optionLabel: string;
  content: string;
  isCorrect: boolean;
}

export interface AdminErrorReport {
  id: number;
  reporterId: number;
  reporterName: string;
  examId: number | null;
  questionId: number | null;
  examTitle: string | null;
  reportScope: string;
  category: string;
  description: string;
  status: AdminReportStatus;
  handlerId: number | null;
  handlerName: string | null;
  handlerNote: string | null;
  resolvedAt: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface AdminReportExamReview {
  id: number;
  title: string;
  materialType: string;
  rawSourceText: string | null;
  visibility: string;
  isModeratedHidden: boolean;
  moderationReason: string | null;
  answerVisibility: string;
  hasAnswerKey: boolean;
  questions: AdminReportExamQuestion[];
}

export interface AdminReportExamQuestion {
  id: number;
  questionOrder: number;
  questionType: string;
  content: string;
  explanation: string | null;
  options: AdminReportExamOption[];
}

export interface AdminReportExamOption {
  optionLabel: string;
  content: string;
  isCorrect: boolean;
}

export interface AdminResolveErrorReportRequest {
  status: 'RESOLVED' | 'DISMISSED';
  handlerNote: string;
}

export function extractApiError(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse) {
    const problem = error.error as ApiProblemDetails | string | null;
    if (typeof problem === 'string' && problem.trim()) {
      return problem;
    }
    if (problem && typeof problem === 'object' && problem.detail) {
      return problem.detail;
    }
  }
  return fallback;
}
