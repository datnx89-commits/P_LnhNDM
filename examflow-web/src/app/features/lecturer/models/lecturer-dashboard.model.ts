export interface RecentExamItem {
  id: number;
  title: string;
  folderPath: string;
  questionCount: number;
  visibility: 'PRIVATE' | 'PUBLIC';
  answerVisibility: 'NONE' | 'WITH_ANSWERS';
  updatedAt: string;
}

export interface SubjectDistributionItem {
  subjectName: string;
  examCount: number;
  percentage: number;
}

export interface PendingErrorReportSummary {
  id: number;
  examId: number | null;
  examTitle: string;
  description: string;
  createdAt: string;
}

export interface LecturerDashboardResponse {
  totalFolders: number;
  totalExams: number;
  publicExams: number;
  pendingReportsCount: number;
  subjectDistribution: SubjectDistributionItem[];
  pendingReports: PendingErrorReportSummary[];
  recentExams: RecentExamItem[];
}
