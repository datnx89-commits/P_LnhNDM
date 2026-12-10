import { signal } from '@angular/core';

export interface StudentSubject {
  id: number;
  name: string;
}

export interface StudentGradeLevel {
  id: number;
  name: string;
}

export interface ExamOption {
  label: 'A' | 'B' | 'C' | 'D';
  content: string;
}

export interface ExamQuestion {
  id: number;
  number: number;
  content: string;
  options: ExamOption[];
  correctAnswer: 'A' | 'B' | 'C' | 'D';
  explanation?: string;
}

export interface StudentExam {
  id: number;
  title: string;
  subjectId: number;
  subjectName: string;
  gradeLevelId: number;
  gradeLevelName: string;
  paperSize: 'A4' | 'A5' | 'B5' | 'Letter';
  durationMinutes: number;
  questionCount: number;
  attemptCount: number;
  hasAnswerKey: boolean;
  questions: ExamQuestion[];
}

export interface StudentCollection {
  id: number;
  title: string;
  description: string;
  lecturerName: string;
  subjectName: string;
  gradeLevelName: string;
  examIds: number[];
}

export interface AttemptAnswerDetail {
  questionNumber: number;
  content: string;
  selectedLabel: 'A' | 'B' | 'C' | 'D' | null;
  selectedText: string;
  correctLabel: 'A' | 'B' | 'C' | 'D';
  correctText: string;
  isCorrect: boolean;
  explanation?: string;
}

export interface StudentAttempt {
  id: number;
  examId: number;
  examTitle: string;
  subjectName: string;
  mode: 'ONLINE' | 'OFFLINE_CHECK';
  correctCount: number;
  totalQuestions: number;
  scorePercent: number;
  durationMinutes: number;
  submittedAt: string;
  answers: AttemptAnswerDetail[];
}

export interface SubjectStatistic {
  subjectId: number;
  subjectName: string;
  attempts: number;
  averagePercent: number;
  highestPercent: number;
  range: 'all' | '7d' | '30d';
}

export interface StudentErrorReport {
  id: number;
  examId: number;
  examTitle: string;
  questionLabel: string;
  category: 'Sai đáp án' | 'Lỗi hiển thị' | 'Thiếu dữ kiện' | 'Vi phạm quy định';
  description: string;
  status: 'PENDING' | 'RESOLVED';
  response: string | null;
  createdAt: string;
}

export const REPORT_CATEGORIES: StudentErrorReport['category'][] = [
  'Sai đáp án',
  'Lỗi hiển thị',
  'Thiếu dữ kiện',
  'Vi phạm quy định',
];

export const STUDENT_SUBJECTS: StudentSubject[] = [
  { id: 1, name: 'Toán học' },
  { id: 2, name: 'Vật lý' },
  { id: 3, name: 'Hóa học' },
  { id: 4, name: 'Tiếng Anh' },
];

export const STUDENT_GRADES: StudentGradeLevel[] = [
  { id: 10, name: 'Lớp 10' },
  { id: 11, name: 'Lớp 11' },
  { id: 12, name: 'Lớp 12' },
];

const MATH_QUESTIONS: ExamQuestion[] = [
  {
    id: 101,
    number: 1,
    content: 'Đỉnh của parabol y = x² - 4x + 3 có tọa độ là?',
    options: [
      { label: 'A', content: 'I(2; 1)' },
      { label: 'B', content: 'I(2; -1)' },
      { label: 'C', content: 'I(-2; 15)' },
      { label: 'D', content: 'I(4; 3)' },
    ],
    correctAnswer: 'B',
    explanation: 'Hoành độ đỉnh x = -b / (2a) = 4 / 2 = 2, tung độ y = 2² - 4(2) + 3 = -1.',
  },
  {
    id: 102,
    number: 2,
    content: 'Hàm số y = -2x² + 4x + 1 đồng biến trên khoảng nào?',
    options: [
      { label: 'A', content: '(-∞; 1)' },
      { label: 'B', content: '(1; +∞)' },
      { label: 'C', content: '(-∞; 2)' },
      { label: 'D', content: '(2; +∞)' },
    ],
    correctAnswer: 'A',
    explanation: 'Vì a = -2 < 0 và trục đối xứng x = 1 nên hàm số đồng biến trên (-∞; 1).',
  },
  {
    id: 103,
    number: 3,
    content: 'Trục đối xứng của đồ thị hàm số y = 3x² - 6x + 5 là đường thẳng nào?',
    options: [
      { label: 'A', content: 'x = -1' },
      { label: 'B', content: 'x = 2' },
      { label: 'C', content: 'x = 1' },
      { label: 'D', content: 'x = -2' },
    ],
    correctAnswer: 'C',
    explanation: 'Trục đối xứng có phương trình x = -(-6)/(2·3) = 1.',
  },
  {
    id: 104,
    number: 4,
    content: 'Giao điểm của parabol y = x² - 3x + 2 với trục tung là điểm nào?',
    options: [
      { label: 'A', content: '(0; 2)' },
      { label: 'B', content: '(2; 0)' },
      { label: 'C', content: '(1; 0)' },
      { label: 'D', content: '(0; -2)' },
    ],
    correctAnswer: 'A',
    explanation: 'Thay x = 0 vào hàm số ta được y = 2, nên giao điểm với Oy là (0; 2).',
  },
  {
    id: 105,
    number: 5,
    content: 'Giá trị nhỏ nhất của hàm số y = x² - 2x + 4 trên ℝ là?',
    options: [
      { label: 'A', content: '1' },
      { label: 'B', content: '2' },
      { label: 'C', content: '4' },
      { label: 'D', content: '3' },
    ],
    correctAnswer: 'D',
    explanation: 'y = (x - 1)² + 3 ≥ 3 với mọi x ∈ ℝ, đạt tại x = 1.',
  },
  {
    id: 106,
    number: 6,
    content: 'Hàm số y = x² - 5x + 6 nhận giá trị âm trên khoảng nào?',
    options: [
      { label: 'A', content: '(2; 3)' },
      { label: 'B', content: '(-∞; 2)' },
      { label: 'C', content: '(3; +∞)' },
      { label: 'D', content: '(-3; -2)' },
    ],
    correctAnswer: 'A',
    explanation:
      'Phương trình x² - 5x + 6 = 0 có hai nghiệm x = 2 và x = 3; a = 1 > 0 nên y < 0 trên (2; 3).',
  },
];

const PHYSICS_QUESTIONS: ExamQuestion[] = [
  {
    id: 201,
    number: 1,
    content: 'Trong chuyển động thẳng đều, đại lượng nào sau đây không đổi theo thời gian?',
    options: [
      { label: 'A', content: 'Tọa độ' },
      { label: 'B', content: 'Quãng đường đi được' },
      { label: 'C', content: 'Vận tốc' },
      { label: 'D', content: 'Độ dịch chuyển' },
    ],
    correctAnswer: 'C',
    explanation:
      'Chuyển động thẳng đều có quỹ đạo thẳng và vectơ vận tốc không đổi theo thời gian.',
  },
  {
    id: 202,
    number: 2,
    content:
      'Công thức liên hệ giữa vận tốc, gia tốc và quãng đường trong chuyển động thẳng biến đổi đều là?',
    options: [
      { label: 'A', content: 'v² - v₀² = 2as' },
      { label: 'B', content: 'v - v₀ = 2as' },
      { label: 'C', content: 'v² + v₀² = 2as' },
      { label: 'D', content: 'v² - v₀² = as' },
    ],
    correctAnswer: 'A',
    explanation: 'Công thức độc lập với thời gian là v² - v₀² = 2as.',
  },
  {
    id: 203,
    number: 3,
    content: 'Đơn vị của gia tốc trong hệ SI là?',
    options: [
      { label: 'A', content: 'm/s' },
      { label: 'B', content: 'm/s²' },
      { label: 'C', content: 'km/h' },
      { label: 'D', content: 'N/kg·s' },
    ],
    correctAnswer: 'B',
    explanation: 'Gia tốc a = Δv / Δt nên đơn vị chuẩn SI là m/s².',
  },
  {
    id: 204,
    number: 4,
    content: 'Một vật rơi tự do từ độ cao 20 m (g = 10 m/s²). Thời gian rơi của vật là?',
    options: [
      { label: 'A', content: '1 s' },
      { label: 'B', content: '2 s' },
      { label: 'C', content: '4 s' },
      { label: 'D', content: '2√2 s' },
    ],
    correctAnswer: 'B',
    explanation: 'h = ½gt² ⇒ t = √(2h/g) = √(40/10) = 2 s.',
  },
];

export const STUDENT_EXAMS: StudentExam[] = [
  {
    id: 1,
    title: 'Kiểm tra 15 phút — Hàm số bậc hai',
    subjectId: 1,
    subjectName: 'Toán học',
    gradeLevelId: 10,
    gradeLevelName: 'Lớp 10',
    paperSize: 'A4',
    durationMinutes: 15,
    questionCount: MATH_QUESTIONS.length,
    attemptCount: 128,
    hasAnswerKey: true,
    questions: MATH_QUESTIONS,
  },
  {
    id: 2,
    title: 'Đề ôn tập Chương 1 — Động học chất điểm',
    subjectId: 2,
    subjectName: 'Vật lý',
    gradeLevelId: 10,
    gradeLevelName: 'Lớp 10',
    paperSize: 'A4',
    durationMinutes: 30,
    questionCount: PHYSICS_QUESTIONS.length,
    attemptCount: 94,
    hasAnswerKey: true,
    questions: PHYSICS_QUESTIONS,
  },
  {
    id: 3,
    title: 'Đề kiểm tra 45 phút — Vectơ và Hệ trục tọa độ',
    subjectId: 1,
    subjectName: 'Toán học',
    gradeLevelId: 10,
    gradeLevelName: 'Lớp 10',
    paperSize: 'A5',
    durationMinutes: 45,
    questionCount: MATH_QUESTIONS.length,
    attemptCount: 62,
    hasAnswerKey: true,
    questions: MATH_QUESTIONS,
  },
  {
    id: 4,
    title: 'Ôn tập Hóa học 11 — Cân bằng hóa học',
    subjectId: 3,
    subjectName: 'Hóa học',
    gradeLevelId: 11,
    gradeLevelName: 'Lớp 11',
    paperSize: 'A4',
    durationMinutes: 30,
    questionCount: PHYSICS_QUESTIONS.length,
    attemptCount: 41,
    hasAnswerKey: true,
    questions: PHYSICS_QUESTIONS,
  },
  {
    id: 5,
    title: 'Đề thi thử THPT Quốc gia — Tiếng Anh (Đề số 01)',
    subjectId: 4,
    subjectName: 'Tiếng Anh',
    gradeLevelId: 12,
    gradeLevelName: 'Lớp 12',
    paperSize: 'A4',
    durationMinutes: 60,
    questionCount: MATH_QUESTIONS.length,
    attemptCount: 215,
    hasAnswerKey: true,
    questions: MATH_QUESTIONS,
  },
];

export const STUDENT_COLLECTIONS: StudentCollection[] = [
  {
    id: 1,
    title: 'Bộ 5 đề ôn thi Giữa kỳ I — Toán 10',
    description: 'Tổng hợp đề kiểm tra 15p và 45p chương Hàm số & Vectơ.',
    lecturerName: 'TS. Nguyễn Minh Tuấn',
    subjectName: 'Toán học',
    gradeLevelName: 'Lớp 10A',
    examIds: [1, 3],
  },
  {
    id: 2,
    title: 'Chuyên đề Vật lý 10 — Động học & Động lực học',
    description: 'Bộ đề luyện tập bám sát chương trình mới kèm lời giải chi tiết.',
    lecturerName: 'ThS. Trần Quốc Bảo',
    subjectName: 'Vật lý',
    gradeLevelName: 'Lớp 10',
    examIds: [2],
  },
];

export const STUDENT_ATTEMPTS: StudentAttempt[] = [
  {
    id: 1,
    examId: 1,
    examTitle: 'Kiểm tra 15 phút — Hàm số bậc hai',
    subjectName: 'Toán học',
    mode: 'ONLINE',
    correctCount: 5,
    totalQuestions: 6,
    scorePercent: 83.3,
    durationMinutes: 12,
    submittedAt: '06/12/2026 14:20',
    answers: [
      {
        questionNumber: 1,
        content: 'Đỉnh của parabol y = x² - 4x + 3 có tọa độ là?',
        selectedLabel: 'B',
        selectedText: 'I(2; -1)',
        correctLabel: 'B',
        correctText: 'I(2; -1)',
        isCorrect: true,
        explanation: 'Hoành độ đỉnh x = 2, tung độ y = -1.',
      },
      {
        questionNumber: 2,
        content: 'Hàm số y = -2x² + 4x + 1 đồng biến trên khoảng nào?',
        selectedLabel: 'B',
        selectedText: '(1; +∞)',
        correctLabel: 'A',
        correctText: '(-∞; 1)',
        isCorrect: false,
        explanation: 'Vì a = -2 < 0 và trục đối xứng x = 1 nên hàm số đồng biến trên (-∞; 1).',
      },
      {
        questionNumber: 3,
        content: 'Trục đối xứng của đồ thị hàm số y = 3x² - 6x + 5 là đường thẳng nào?',
        selectedLabel: 'C',
        selectedText: 'x = 1',
        correctLabel: 'C',
        correctText: 'x = 1',
        isCorrect: true,
        explanation: 'Trục đối xứng x = -b / (2a) = 1.',
      },
      {
        questionNumber: 4,
        content: 'Giao điểm của parabol y = x² - 3x + 2 với trục tung là điểm nào?',
        selectedLabel: 'A',
        selectedText: '(0; 2)',
        correctLabel: 'A',
        correctText: '(0; 2)',
        isCorrect: true,
      },
      {
        questionNumber: 5,
        content: 'Giá trị nhỏ nhất của hàm số y = x² - 2x + 4 trên ℝ là?',
        selectedLabel: 'D',
        selectedText: '3',
        correctLabel: 'D',
        correctText: '3',
        isCorrect: true,
      },
      {
        questionNumber: 6,
        content: 'Hàm số y = x² - 5x + 6 nhận giá trị âm trên khoảng nào?',
        selectedLabel: 'A',
        selectedText: '(2; 3)',
        correctLabel: 'A',
        correctText: '(2; 3)',
        isCorrect: true,
      },
    ],
  },
  {
    id: 2,
    examId: 2,
    examTitle: 'Đề ôn tập Chương 1 — Động học chất điểm',
    subjectName: 'Vật lý',
    mode: 'ONLINE',
    correctCount: 3,
    totalQuestions: 4,
    scorePercent: 75.0,
    durationMinutes: 18,
    submittedAt: '05/12/2026 20:15',
    answers: [
      {
        questionNumber: 1,
        content: 'Trong chuyển động thẳng đều, đại lượng nào sau đây không đổi theo thời gian?',
        selectedLabel: 'C',
        selectedText: 'Vận tốc',
        correctLabel: 'C',
        correctText: 'Vận tốc',
        isCorrect: true,
      },
      {
        questionNumber: 2,
        content:
          'Công thức liên hệ giữa vận tốc, gia tốc và quãng đường trong chuyển động thẳng biến đổi đều là?',
        selectedLabel: 'A',
        selectedText: 'v² - v₀² = 2as',
        correctLabel: 'A',
        correctText: 'v² - v₀² = 2as',
        isCorrect: true,
      },
      {
        questionNumber: 3,
        content: 'Đơn vị của gia tốc trong hệ SI là?',
        selectedLabel: 'A',
        selectedText: 'm/s',
        correctLabel: 'B',
        correctText: 'm/s²',
        isCorrect: false,
        explanation: 'Đơn vị chuẩn SI của gia tốc là m/s².',
      },
      {
        questionNumber: 4,
        content: 'Một vật rơi tự do từ độ cao 20 m (g = 10 m/s²). Thời gian rơi của vật là?',
        selectedLabel: 'B',
        selectedText: '2 s',
        correctLabel: 'B',
        correctText: '2 s',
        isCorrect: true,
      },
    ],
  },
  {
    id: 3,
    examId: 1,
    examTitle: 'Kiểm tra 15 phút — Hàm số bậc hai',
    subjectName: 'Toán học',
    mode: 'OFFLINE_CHECK',
    correctCount: 6,
    totalQuestions: 6,
    scorePercent: 100.0,
    durationMinutes: 10,
    submittedAt: '04/12/2026 09:40',
    answers: [
      {
        questionNumber: 1,
        content: 'Đỉnh của parabol y = x² - 4x + 3 có tọa độ là?',
        selectedLabel: 'B',
        selectedText: 'I(2; -1)',
        correctLabel: 'B',
        correctText: 'I(2; -1)',
        isCorrect: true,
      },
    ],
  },
];

export const STUDENT_SUBJECT_STATS: SubjectStatistic[] = [
  {
    subjectId: 1,
    subjectName: 'Toán học',
    attempts: 7,
    averagePercent: 86.5,
    highestPercent: 100,
    range: 'all',
  },
  {
    subjectId: 2,
    subjectName: 'Vật lý',
    attempts: 5,
    averagePercent: 78.0,
    highestPercent: 88.0,
    range: 'all',
  },
  {
    subjectId: 3,
    subjectName: 'Hóa học',
    attempts: 3,
    averagePercent: 81.2,
    highestPercent: 90.0,
    range: 'all',
  },
  {
    subjectId: 1,
    subjectName: 'Toán học',
    attempts: 3,
    averagePercent: 88.9,
    highestPercent: 100,
    range: '7d',
  },
  {
    subjectId: 2,
    subjectName: 'Vật lý',
    attempts: 2,
    averagePercent: 75.0,
    highestPercent: 80.0,
    range: '7d',
  },
  {
    subjectId: 1,
    subjectName: 'Toán học',
    attempts: 5,
    averagePercent: 85.4,
    highestPercent: 100,
    range: '30d',
  },
  {
    subjectId: 2,
    subjectName: 'Vật lý',
    attempts: 4,
    averagePercent: 79.5,
    highestPercent: 88.0,
    range: '30d',
  },
  {
    subjectId: 3,
    subjectName: 'Hóa học',
    attempts: 2,
    averagePercent: 82.5,
    highestPercent: 90.0,
    range: '30d',
  },
];

export const STUDENT_REPORTS: StudentErrorReport[] = [
  {
    id: 1,
    examId: 1,
    examTitle: 'Kiểm tra 15 phút — Hàm số bậc hai',
    questionLabel: 'Câu 3',
    category: 'Thiếu dữ kiện',
    description: 'Thiếu điều kiện m != 0.',
    status: 'PENDING',
    response: null,
    createdAt: '06/12/2026 15:05',
  },
  {
    id: 2,
    examId: 1,
    examTitle: 'Kiểm tra 15 phút — Hàm số bậc hai',
    questionLabel: 'Câu 5',
    category: 'Sai đáp án',
    description: 'Đáp án đúng phải là B.',
    status: 'RESOLVED',
    response: 'Đã cập nhật lại đáp án B. Cảm ơn em.',
    createdAt: '03/12/2026 11:20',
  },
];

// shortcut: client-side in-memory signals for bookmarks and reports until API integration
export const studentBookmarkedIds = signal<number[]>([1, 2]);
export const studentReportsStore = signal<StudentErrorReport[]>([...STUDENT_REPORTS]);

export function toggleStudentBookmark(examId: number): boolean {
  let added = false;
  studentBookmarkedIds.update((ids) => {
    if (ids.includes(examId)) {
      added = false;
      return ids.filter((id) => id !== examId);
    }
    added = true;
    return [examId, ...ids];
  });
  return added;
}

export function findStudentExam(id: number): StudentExam {
  return STUDENT_EXAMS.find((e) => e.id === id) ?? STUDENT_EXAMS[0];
}

export function findStudentCollection(id: number): StudentCollection {
  return STUDENT_COLLECTIONS.find((c) => c.id === id) ?? STUDENT_COLLECTIONS[0];
}

export function findStudentAttempt(id: number): StudentAttempt {
  return STUDENT_ATTEMPTS.find((a) => a.id === id) ?? STUDENT_ATTEMPTS[0];
}
