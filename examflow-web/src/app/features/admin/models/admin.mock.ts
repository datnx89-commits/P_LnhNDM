export type AdminUserRole = 'ADMIN' | 'LECTURER' | 'STUDENT';
export type AdminUserStatus = 'ACTIVE' | 'LOCKED';

export interface AdminUser {
  id: number;
  fullName: string;
  email: string;
  role: AdminUserRole;
  status: AdminUserStatus;
  tokenVersion: number;
  lockReason?: string;
}

export interface AdminSubject {
  id: number;
  code: string;
  name: string;
  folderCount: number;
  isHidden: boolean;
}

export interface AdminGradeLevel {
  id: number;
  sortOrder: number;
  code: string;
  name: string;
  isHidden: boolean;
}

export interface AdminPublicExam {
  id: number;
  title: string;
  subjectName: string;
  gradeName: string;
  lecturerName: string;
  questionCount: number;
  isModeratedHidden: boolean;
  moderationReason?: string;
}

export type AdminReportStatus = 'PENDING' | 'RESOLVED' | 'DISMISSED';

export interface AdminReport {
  id: number;
  categoryLabel: string;
  categoryBadge: 'badge-rose' | 'badge-amber' | 'badge-sky';
  targetLabel: string;
  description: string;
  reporterName: string;
  createdAt: string;
  status: AdminReportStatus;
  resolutionNote?: string;
}

export interface AdminAuditLog {
  id: number;
  timestamp: string;
  actorName: string;
  action: string;
  target: string;
  ip: string;
  details: Record<string, unknown>;
}

export interface SubjectDistributionItem {
  name: string;
  examCount: number;
  percent: number;
  barColor: string;
}

export const INITIAL_ADMIN_STATS = {
  totalUsers: 1284,
  totalExams: 412,
  publicExams: 270,
  openReports: 3,
};

export const SUBJECT_DISTRIBUTION: SubjectDistributionItem[] = [
  { name: 'Toán học', examCount: 120, percent: 100, barColor: 'var(--color-ink)' },
  { name: 'Vật lý', examCount: 85, percent: 70, barColor: 'var(--color-sky)' },
  { name: 'Tiếng Anh', examCount: 65, percent: 54, barColor: 'var(--color-ink)' },
];

export const INITIAL_ADMIN_USERS: AdminUser[] = [
  {
    id: 1,
    fullName: 'Nguyễn Quang Phúc',
    email: 'phuc.admin@examflow.edu.vn',
    role: 'ADMIN',
    status: 'ACTIVE',
    tokenVersion: 1,
  },
  {
    id: 2,
    fullName: 'TS. Nguyễn Minh Tuấn',
    email: 'tuan.nguyen@examflow.edu.vn',
    role: 'LECTURER',
    status: 'ACTIVE',
    tokenVersion: 1,
  },
  {
    id: 3,
    fullName: 'ThS. Trần Thu Hà',
    email: 'ha.tran@examflow.edu.vn',
    role: 'LECTURER',
    status: 'ACTIVE',
    tokenVersion: 2,
  },
  {
    id: 4,
    fullName: 'Lê Hoàng Nam',
    email: 'nam.le@student.examflow.edu.vn',
    role: 'STUDENT',
    status: 'ACTIVE',
    tokenVersion: 1,
  },
  {
    id: 5,
    fullName: 'Phạm Minh Khôi',
    email: 'khoi.pham@student.examflow.edu.vn',
    role: 'STUDENT',
    status: 'LOCKED',
    tokenVersion: 3,
    lockReason: 'Spam báo cáo sai nhiều lần liên tiếp',
  },
];

export const INITIAL_ADMIN_SUBJECTS: AdminSubject[] = [
  { id: 1, code: 'MATH', name: 'Toán học', folderCount: 48, isHidden: false },
  { id: 2, code: 'PHYS', name: 'Vật lý', folderCount: 31, isHidden: false },
  { id: 3, code: 'CHEM', name: 'Hóa học', folderCount: 24, isHidden: false },
  { id: 4, code: 'ENG', name: 'Tiếng Anh', folderCount: 39, isHidden: false },
  { id: 5, code: 'HIST', name: 'Lịch sử', folderCount: 12, isHidden: true },
];

export const INITIAL_ADMIN_GRADES: AdminGradeLevel[] = [
  { id: 1, sortOrder: 1, code: 'G10', name: 'Lớp 10', isHidden: false },
  { id: 2, sortOrder: 2, code: 'G11', name: 'Lớp 11', isHidden: false },
  { id: 3, sortOrder: 3, code: 'G12', name: 'Lớp 12', isHidden: false },
  { id: 4, sortOrder: 4, code: 'UNI1', name: 'Đại học — Năm 1', isHidden: false },
  { id: 5, sortOrder: 5, code: 'G09', name: 'Lớp 9 (Lưu trữ)', isHidden: true },
];

export const INITIAL_ADMIN_PUBLIC_EXAMS: AdminPublicExam[] = [
  {
    id: 92,
    title: 'Kiểm tra 15 phút — Hàm số bậc hai',
    subjectName: 'Toán học',
    gradeName: 'Lớp 10',
    lecturerName: 'TS. Nguyễn Minh Tuấn',
    questionCount: 15,
    isModeratedHidden: false,
  },
  {
    id: 108,
    title: 'Đề ôn tập Dao động điều hòa — Chương 1',
    subjectName: 'Vật lý',
    gradeName: 'Lớp 12',
    lecturerName: 'ThS. Trần Thu Hà',
    questionCount: 40,
    isModeratedHidden: false,
  },
  {
    id: 114,
    title: 'Đề thi thử THPT Quốc gia — Tiếng Anh #04',
    subjectName: 'Tiếng Anh',
    gradeName: 'Lớp 12',
    lecturerName: 'ThS. Trần Thu Hà',
    questionCount: 50,
    isModeratedHidden: true,
    moderationReason: 'Chứa liên kết quảng cáo ngoài luồng trong phần hướng dẫn.',
  },
];

export const INITIAL_ADMIN_REPORTS: AdminReport[] = [
  {
    id: 501,
    categoryLabel: 'Vi phạm quy định',
    categoryBadge: 'badge-rose',
    targetLabel: 'Đề ôn tập mẫu #92',
    description: 'Nội dung chứa liên kết quảng cáo ngoài luồng.',
    reporterName: 'Lê Hoàng Nam',
    createdAt: '07/12/2026 10:42',
    status: 'PENDING',
  },
  {
    id: 502,
    categoryLabel: 'Lỗi hiển thị công thức',
    categoryBadge: 'badge-sky',
    targetLabel: 'Đề ôn tập Dao động điều hòa #108',
    description: 'Câu 14 hiển thị ký tự LaTeX bị tràn khung trên thiết bị di động.',
    reporterName: 'Trần Bảo Ngọc',
    createdAt: '06/12/2026 16:20',
    status: 'PENDING',
  },
  {
    id: 503,
    categoryLabel: 'Nội dung trùng lặp',
    categoryBadge: 'badge-amber',
    targetLabel: 'Đề thi thử Tiếng Anh #114',
    description: 'Sao chép nguyên văn đề có bản quyền của đơn vị khác.',
    reporterName: 'TS. Nguyễn Minh Tuấn',
    createdAt: '05/12/2026 09:10',
    status: 'RESOLVED',
    resolutionNote: 'Đã kiểm tra và ẩn bài kiểm tra vi phạm khỏi thư viện công khai.',
  },
];

export const INITIAL_ADMIN_AUDIT_LOGS: AdminAuditLog[] = [
  {
    id: 9001,
    timestamp: '07/12/2026 11:15',
    actorName: 'Nguyễn Quang Phúc',
    action: 'HIDE_PUBLIC_EXAM',
    target: 'EXAM #92',
    ip: '14.161.22.10',
    details: {
      before: { isModeratedHidden: false },
      after: { isModeratedHidden: true, reason: 'Chứa liên kết quảng cáo' },
    },
  },
  {
    id: 9002,
    timestamp: '07/12/2026 09:48',
    actorName: 'Nguyễn Quang Phúc',
    action: 'LOCK_USER',
    target: 'USER #5',
    ip: '14.161.22.10',
    details: {
      before: { status: 'ACTIVE', tokenVersion: 2 },
      after: { status: 'LOCKED', tokenVersion: 3, reason: 'Spam báo cáo sai nhiều lần liên tiếp' },
    },
  },
  {
    id: 9003,
    timestamp: '06/12/2026 17:05',
    actorName: 'Nguyễn Quang Phúc',
    action: 'UPDATE_CATEGORY',
    target: 'SUBJECT #5 (HIST)',
    ip: '14.161.22.10',
    details: {
      before: { isHidden: false },
      after: { isHidden: true, rule: 'BR-17' },
    },
  },
  {
    id: 9004,
    timestamp: '05/12/2026 14:30',
    actorName: 'Nguyễn Quang Phúc',
    action: 'RESOLVE_REPORT',
    target: 'REPORT #503',
    ip: '14.161.22.10',
    details: {
      before: { status: 'PENDING' },
      after: { status: 'RESOLVED', note: 'Đã kiểm tra và ẩn bài kiểm tra vi phạm.' },
    },
  },
];
