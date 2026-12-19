export type MaterialType = 'EXAM' | 'WORKSHEET' | 'PRACTICE';
export type Visibility = 'PUBLIC' | 'PRIVATE';
export type AnswerMode = 'WITH_ANSWERS' | 'NONE';
export type PaperSize = 'A4' | 'A5' | 'B5' | 'LETTER';

export interface LecturerFolder {
  id: number;
  name: string;
  level: number;
  parentId: number | null;
  subjectId: number;
  subjectName: string;
}

export interface ParsedOption {
  label: string;
  text: string;
  isCorrect: boolean;
}

export interface ParsedQuestion {
  index: number;
  type: 'SINGLE_CHOICE' | 'MULTIPLE_CHOICE' | 'TEXT_ONLY';
  stem: string;
  options: ParsedOption[];
  explanation?: string;
}

export interface LecturerExam {
  id: number;
  title: string;
  folderId: number;
  folderPath: string;
  subjectName: string;
  gradeLevelName: string;
  materialType: MaterialType;
  paperSize: PaperSize;
  visibility: Visibility;
  answerMode: AnswerMode;
  questionCount: number;
  pdfDownloads: number;
  onlineAttempts: number;
  avgScore: number;
  updatedAt: string;
  shareSlug: string;
  rawText: string;
}

export interface LecturerCollection {
  id: number;
  title: string;
  description: string;
  subjectName: string;
  gradeLevelName: string;
  visibility: Visibility;
  examIds: number[];
}

export interface HeaderTemplate {
  id: number;
  name: string;
  schoolName: string;
  departmentName: string;
  showStudentInfo: boolean;
  isDefault: boolean;
}

export interface PrintPreset {
  id: number;
  name: string;
  paperSize: PaperSize;
  columns: 1 | 2;
  fontSizePt: number;
  marginsMm: string;
  isDefault: boolean;
}

export interface ErrorReportItem {
  id: number;
  examId: number;
  examTitle: string;
  questionLabel: string;
  reporterName: string;
  category: string;
  description: string;
  status: 'OPEN' | 'RESOLVED' | 'DISMISSED';
  responseNote?: string;
}

export interface TrashItem {
  id: number;
  itemType: 'FOLDER' | 'EXAM';
  name: string;
  daysLeft: number;
}

export const DEFAULT_RAW_EXAM_TEXT = `Câu 1: Giá trị lớn nhất của hàm số y = -x^2 + 4x + 1 trên R là?
A. 3
*B. 5
C. 1
D. 4
Giải thích: Hoành độ đỉnh x = 2, thay vào được y = 5.

Câu 2: Chọn khẳng định đúng về nghiệm của phương trình x^2 - 5x + 6 = 0.
*A. x = 2 hoặc x = 3
B. x = -2 hoặc x = -3
C. Vô nghiệm
D. x = 1`;

export const MOCK_FOLDERS: LecturerFolder[] = [
  { id: 1, name: 'Toán học', level: 1, parentId: null, subjectId: 1, subjectName: 'Toán học' },
  { id: 2, name: 'Lớp 10A', level: 2, parentId: 1, subjectId: 1, subjectName: 'Toán học' },
  { id: 3, name: 'Lớp 10B', level: 2, parentId: 1, subjectId: 1, subjectName: 'Toán học' },
  { id: 4, name: 'Vật lý', level: 1, parentId: null, subjectId: 2, subjectName: 'Vật lý' },
  {
    id: 5,
    name: 'Chương 1 - Động học',
    level: 2,
    parentId: 4,
    subjectId: 2,
    subjectName: 'Vật lý',
  },
  { id: 6, name: 'Tiếng Anh', level: 1, parentId: null, subjectId: 4, subjectName: 'Tiếng Anh' },
];

export const MOCK_EXAMS: LecturerExam[] = [
  {
    id: 1,
    title: 'Kiểm tra 15 phút — Hàm số bậc hai',
    folderId: 2,
    folderPath: 'Toán học / Lớp 10A',
    subjectName: 'Toán học',
    gradeLevelName: 'Lớp 10A',
    materialType: 'EXAM',
    paperSize: 'A4',
    visibility: 'PUBLIC',
    answerMode: 'WITH_ANSWERS',
    questionCount: 15,
    pdfDownloads: 32,
    onlineAttempts: 48,
    avgScore: 81.2,
    updatedAt: '07/12/2026',
    shareSlug: 'ham-so-bac-hai-10a',
    rawText: `Câu 1: Đỉnh của parabol y = x^2 - 4x + 3 có tọa độ là?
A. I(2; 1)
*B. I(2; -1)
C. I(-2; 15)
D. I(4; 3)
Giải thích: Hoành độ đỉnh x = -b / (2a) = 2, thay vào hàm số được y = -1.

Câu 2: Hàm số y = -2x^2 + 4x + 1 đồng biến trên khoảng nào?
*A. (-∞; 1)
B. (1; +∞)
C. (-∞; 2)
D. (2; +∞)`,
  },
  {
    id: 2,
    title: 'Kiểm tra Giữa kỳ I — Hình học 10',
    folderId: 2,
    folderPath: 'Toán học / Lớp 10A',
    subjectName: 'Toán học',
    gradeLevelName: 'Lớp 10A',
    materialType: 'EXAM',
    paperSize: 'A4',
    visibility: 'PRIVATE',
    answerMode: 'NONE',
    questionCount: 30,
    pdfDownloads: 14,
    onlineAttempts: 0,
    avgScore: 0,
    updatedAt: '05/12/2026',
    shareSlug: 'giua-ky-1-hinh-hoc-10',
    rawText: DEFAULT_RAW_EXAM_TEXT,
  },
  {
    id: 3,
    title: 'Đề ôn tập Chương 1 — Động học',
    folderId: 5,
    folderPath: 'Vật lý / Chương 1 - Động học',
    subjectName: 'Vật lý',
    gradeLevelName: 'Lớp 10A',
    materialType: 'PRACTICE',
    paperSize: 'A4',
    visibility: 'PUBLIC',
    answerMode: 'WITH_ANSWERS',
    questionCount: 20,
    pdfDownloads: 46,
    onlineAttempts: 92,
    avgScore: 76.5,
    updatedAt: '03/12/2026',
    shareSlug: 'on-tap-dong-hoc-10',
    rawText: DEFAULT_RAW_EXAM_TEXT,
  },
  {
    id: 4,
    title: 'Phiếu bài tập Vectơ cơ bản',
    folderId: 3,
    folderPath: 'Toán học / Lớp 10B',
    subjectName: 'Toán học',
    gradeLevelName: 'Lớp 10B',
    materialType: 'WORKSHEET',
    paperSize: 'A5',
    visibility: 'PUBLIC',
    answerMode: 'NONE',
    questionCount: 10,
    pdfDownloads: 22,
    onlineAttempts: 31,
    avgScore: 74.0,
    updatedAt: '01/12/2026',
    shareSlug: 'phieu-bai-tap-vecto',
    rawText: DEFAULT_RAW_EXAM_TEXT,
  },
];

export const MOCK_COLLECTIONS: LecturerCollection[] = [
  {
    id: 1,
    title: 'Bộ 5 đề ôn thi Giữa kỳ I — Toán 10',
    description: 'Tổng hợp đề kiểm tra 15p và 45p chương Hàm số & Vectơ.',
    subjectName: 'Toán học',
    gradeLevelName: 'Lớp 10A',
    visibility: 'PUBLIC',
    examIds: [1, 4],
  },
  {
    id: 2,
    title: 'Bộ đề ôn tập Động học — Vật lý 10',
    description: 'Các đề trắc nghiệm chọn lọc giúp học sinh ôn luyện Chương 1.',
    subjectName: 'Vật lý',
    gradeLevelName: 'Lớp 10A',
    visibility: 'PRIVATE',
    examIds: [3],
  },
];

export const MOCK_HEADER_TEMPLATES: HeaderTemplate[] = [
  {
    id: 1,
    name: 'Mẫu chuẩn THPT Chu Văn An',
    schoolName: 'THPT Chuyên Chu Văn An',
    departmentName: 'Toán - Tin',
    showStudentInfo: true,
    isDefault: true,
  },
  {
    id: 2,
    name: 'Mẫu kiểm tra nhanh 15 phút',
    schoolName: 'Đại học FPT',
    departmentName: 'Kỹ thuật phần mềm',
    showStudentInfo: true,
    isDefault: false,
  },
];

export const MOCK_PRINT_PRESETS: PrintPreset[] = [
  {
    id: 1,
    name: 'A4 - 1 cột tiêu chuẩn',
    paperSize: 'A4',
    columns: 1,
    fontSizePt: 12.0,
    marginsMm: '15 / 15 / 15 / 15',
    isDefault: true,
  },
  {
    id: 2,
    name: 'A4 - 2 cột tiết kiệm giấy',
    paperSize: 'A4',
    columns: 2,
    fontSizePt: 11.0,
    marginsMm: '12 / 12 / 12 / 12',
    isDefault: false,
  },
];

export const MOCK_ERROR_REPORTS: ErrorReportItem[] = [
  {
    id: 1,
    examId: 1,
    examTitle: 'Kiểm tra 15 phút — Hàm số bậc hai',
    questionLabel: 'Câu 3',
    reporterName: 'Trần Thảo Vy',
    category: 'Thiếu dữ kiện',
    description: 'Đề thiếu điều kiện m != 0 ở câu trắc nghiệm 3.',
    status: 'OPEN',
  },
  {
    id: 2,
    examId: 3,
    examTitle: 'Đề ôn tập Chương 1 — Động học',
    questionLabel: 'Câu 7',
    reporterName: 'Nguyễn Minh Quân',
    category: 'Sai đáp án',
    description: 'Đáp án câu 7 bị nhầm giữa A và C.',
    status: 'OPEN',
  },
];

export const MOCK_TRASH_ITEMS: TrashItem[] = [
  { id: 101, itemType: 'FOLDER', name: 'Nháp đề HK1 năm cũ', daysLeft: 28 },
  { id: 201, itemType: 'EXAM', name: 'Kiểm tra 15 phút — Bất phương trình (Bản cũ)', daysLeft: 24 },
];

export function parseRawExamText(raw: string): ParsedQuestion[] {
  const blocks = raw
    .replace(/\r\n/g, '\n')
    .split(/\n\s*\n+/)
    .map((b) => b.trim())
    .filter(Boolean);

  const parsed: ParsedQuestion[] = [];
  for (const block of blocks) {
    const lines = block
      .split('\n')
      .map((l) => l.trim())
      .filter(Boolean);
    const stemLines: string[] = [];
    const options: ParsedOption[] = [];
    let explanation: string | undefined;

    for (const line of lines) {
      const expMatch = /^Giải thích\s*:\s*(.*)$/i.exec(line);
      if (expMatch) {
        explanation = expMatch[1].trim();
        continue;
      }
      const optMatch = /^(\*)?([A-H])[\.\)]\s*(.*)$/.exec(line);
      if (optMatch) {
        options.push({
          isCorrect: Boolean(optMatch[1]),
          label: optMatch[2],
          text: optMatch[3].trim(),
        });
        continue;
      }
      stemLines.push(line.replace(/^Câu\s+\d+\s*[:\.]\s*/i, ''));
    }

    // Chỉ nhận diện câu hợp lệ khi có ít nhất 2 phương án lựa chọn (tránh tách bừa văn bản thường như Wikipedia).
    if (options.length < 2) {
      continue;
    }

    const correctCount = options.filter((o) => o.isCorrect).length;
    const type: ParsedQuestion['type'] = correctCount > 1 ? 'MULTIPLE_CHOICE' : 'SINGLE_CHOICE';

    parsed.push({
      index: parsed.length + 1,
      type,
      stem: stemLines.join(' ').trim() || '(Chưa có nội dung câu hỏi)',
      options,
      explanation,
    });
  }

  return parsed;
}
