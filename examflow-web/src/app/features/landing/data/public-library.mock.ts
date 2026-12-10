export interface PublicExamOption {
  optionLabel: string;
  content: string;
  isCorrect?: boolean;
}

export interface PublicExamQuestion {
  id: number;
  content: string;
  options: PublicExamOption[];
}

export interface PublicExam {
  id: number;
  title: string;
  subjectId: number;
  subjectName: string;
  gradeLevelId: number;
  gradeLevelName: string;
  paperSize: 'A4' | 'A5' | 'B5';
  durationMinutes: number;
  questionCount: number;
  attemptCount: number;
  lecturerName: string;
  hasAnswerKey: boolean;
  questions: PublicExamQuestion[];
}

export interface PublicCollection {
  id: number;
  title: string;
  description: string;
  subjectName: string;
  gradeLevelName: string;
  lecturerName: string;
  examIds: number[];
}

export interface LookupOption {
  id: number;
  name: string;
}

export const PUBLIC_SUBJECTS: LookupOption[] = [
  { id: 1, name: 'Toán học' },
  { id: 2, name: 'Vật lý' },
  { id: 3, name: 'Hóa học' },
  { id: 4, name: 'Tiếng Anh' },
  { id: 5, name: 'Tin học' },
];

export const PUBLIC_GRADE_LEVELS: LookupOption[] = [
  { id: 10, name: 'Lớp 10A' },
  { id: 11, name: 'Lớp 11A' },
  { id: 12, name: 'Lớp 12A' },
  { id: 13, name: 'Đại học · Năm 1' },
];

export const PUBLIC_EXAMS: PublicExam[] = [
  {
    id: 101,
    title: 'Kiểm tra 15 phút — Hàm số bậc hai',
    subjectId: 1,
    subjectName: 'Toán học',
    gradeLevelId: 10,
    gradeLevelName: 'Lớp 10A',
    paperSize: 'A4',
    durationMinutes: 15,
    questionCount: 15,
    attemptCount: 248,
    lecturerName: 'TS. Nguyễn Minh Tuấn',
    hasAnswerKey: true,
    questions: [
      {
        id: 1,
        content: 'Câu 1: Đỉnh của parabol y = x² - 4x + 3 có tọa độ là?',
        options: [
          { optionLabel: 'A', content: 'I(2; 1)' },
          { optionLabel: 'B', content: 'I(2; -1)', isCorrect: true },
          { optionLabel: 'C', content: 'I(-2; 15)' },
          { optionLabel: 'D', content: 'I(4; 3)' },
        ],
      },
      {
        id: 2,
        content: 'Câu 2: Hàm số y = -2x² + 4x + 1 đồng biến trên khoảng nào dưới đây?',
        options: [
          { optionLabel: 'A', content: '(-∞; 1)', isCorrect: true },
          { optionLabel: 'B', content: '(1; +∞)' },
          { optionLabel: 'C', content: '(-∞; 2)' },
          { optionLabel: 'D', content: '(2; +∞)' },
        ],
      },
      {
        id: 3,
        content: 'Câu 3: Trục đối xứng của đồ thị hàm số y = 3x² - 6x + 5 là đường thẳng nào?',
        options: [
          { optionLabel: 'A', content: 'x = -1' },
          { optionLabel: 'B', content: 'x = 1', isCorrect: true },
          { optionLabel: 'C', content: 'x = 2' },
          { optionLabel: 'D', content: 'y = 1' },
        ],
      },
      {
        id: 4,
        content: 'Câu 4: Giá trị nhỏ nhất của hàm số y = x² - 2x + 4 trên tập số thực R là?',
        options: [
          { optionLabel: 'A', content: '2' },
          { optionLabel: 'B', content: '3', isCorrect: true },
          { optionLabel: 'C', content: '4' },
          { optionLabel: 'D', content: '1' },
        ],
      },
    ],
  },
  {
    id: 102,
    title: 'Đề kiểm tra 45 phút — Động lực học chất điểm',
    subjectId: 2,
    subjectName: 'Vật lý',
    gradeLevelId: 10,
    gradeLevelName: 'Lớp 10A',
    paperSize: 'A4',
    durationMinutes: 45,
    questionCount: 30,
    attemptCount: 164,
    lecturerName: 'ThS. Phạm Đức Huy',
    hasAnswerKey: true,
    questions: [
      {
        id: 1,
        content: 'Câu 1: Theo định luật II Newton, gia tốc của một vật có độ lớn tỉ lệ thuận với?',
        options: [
          { optionLabel: 'A', content: 'Khối lượng của vật' },
          { optionLabel: 'B', content: 'Độ lớn hợp lực tác dụng lên vật', isCorrect: true },
          { optionLabel: 'C', content: 'Vận tốc ban đầu của vật' },
          { optionLabel: 'D', content: 'Quãng đường vật đi được' },
        ],
      },
      {
        id: 2,
        content: 'Câu 2: Đơn vị của lực trong hệ đo lường quốc tế SI là gì?',
        options: [
          { optionLabel: 'A', content: 'Joule (J)' },
          { optionLabel: 'B', content: 'Watt (W)' },
          { optionLabel: 'C', content: 'Newton (N)', isCorrect: true },
          { optionLabel: 'D', content: 'Pascal (Pa)' },
        ],
      },
      {
        id: 3,
        content:
          'Câu 3: Một vật khối lượng 2 kg chịu tác dụng của hợp lực 6 N thì thu được gia tốc bằng bao nhiêu?',
        options: [
          { optionLabel: 'A', content: '12 m/s²' },
          { optionLabel: 'B', content: '3 m/s²', isCorrect: true },
          { optionLabel: 'C', content: '0,33 m/s²' },
          { optionLabel: 'D', content: '4 m/s²' },
        ],
      },
    ],
  },
  {
    id: 103,
    title: 'Ôn tập Giữa kỳ I — Bảng tuần hoàn & Liên kết hóa học',
    subjectId: 3,
    subjectName: 'Hóa học',
    gradeLevelId: 10,
    gradeLevelName: 'Lớp 10A',
    paperSize: 'B5',
    durationMinutes: 45,
    questionCount: 25,
    attemptCount: 132,
    lecturerName: 'Cô Đặng Thu Hà',
    hasAnswerKey: true,
    questions: [
      {
        id: 1,
        content: 'Câu 1: Nguyên tố có cấu hình electron 1s² 2s² 2p⁶ 3s¹ thuộc chu kỳ và nhóm nào?',
        options: [
          { optionLabel: 'A', content: 'Chu kỳ 3, nhóm IA', isCorrect: true },
          { optionLabel: 'B', content: 'Chu kỳ 2, nhóm IA' },
          { optionLabel: 'C', content: 'Chu kỳ 3, nhóm IIA' },
          { optionLabel: 'D', content: 'Chu kỳ 4, nhóm IA' },
        ],
      },
      {
        id: 2,
        content: 'Câu 2: Liên kết trong phân tử NaCl là loại liên kết hóa học nào?',
        options: [
          { optionLabel: 'A', content: 'Liên kết cộng hóa trị không cực' },
          { optionLabel: 'B', content: 'Liên kết ion', isCorrect: true },
          { optionLabel: 'C', content: 'Liên kết hiđro' },
          { optionLabel: 'D', content: 'Liên kết kim loại' },
        ],
      },
    ],
  },
  {
    id: 104,
    title: 'Practice Test — Tenses & Conditionals (Unit 1–3)',
    subjectId: 4,
    subjectName: 'Tiếng Anh',
    gradeLevelId: 11,
    gradeLevelName: 'Lớp 11A',
    paperSize: 'A5',
    durationMinutes: 30,
    questionCount: 20,
    attemptCount: 310,
    lecturerName: 'ThS. Vũ Ngọc Mai',
    hasAnswerKey: true,
    questions: [
      {
        id: 1,
        content: 'Question 1: If she _____ earlier, she would not have missed the train.',
        options: [
          { optionLabel: 'A', content: 'leaves' },
          { optionLabel: 'B', content: 'left' },
          { optionLabel: 'C', content: 'had left', isCorrect: true },
          { optionLabel: 'D', content: 'would leave' },
        ],
      },
      {
        id: 2,
        content: 'Question 2: By the time we arrived at the hall, the lecture _____ already.',
        options: [
          { optionLabel: 'A', content: 'started' },
          { optionLabel: 'B', content: 'has started' },
          { optionLabel: 'C', content: 'had started', isCorrect: true },
          { optionLabel: 'D', content: 'starts' },
        ],
      },
    ],
  },
  {
    id: 105,
    title: 'Kiểm tra 45 phút — Đạo hàm & Ứng dụng khảo sát hàm số',
    subjectId: 1,
    subjectName: 'Toán học',
    gradeLevelId: 12,
    gradeLevelName: 'Lớp 12A',
    paperSize: 'A4',
    durationMinutes: 45,
    questionCount: 25,
    attemptCount: 415,
    lecturerName: 'TS. Nguyễn Minh Tuấn',
    hasAnswerKey: true,
    questions: [
      {
        id: 1,
        content: 'Câu 1: Hàm số y = x³ - 3x + 2 đạt cực đại tại điểm nào?',
        options: [
          { optionLabel: 'A', content: 'x = 1' },
          { optionLabel: 'B', content: 'x = -1', isCorrect: true },
          { optionLabel: 'C', content: 'x = 0' },
          { optionLabel: 'D', content: 'x = 2' },
        ],
      },
      {
        id: 2,
        content: 'Câu 2: Số tiệm cận đứng của đồ thị hàm số y = (2x + 1)/(x - 3) là?',
        options: [
          { optionLabel: 'A', content: '0' },
          { optionLabel: 'B', content: '1', isCorrect: true },
          { optionLabel: 'C', content: '2' },
          { optionLabel: 'D', content: '3' },
        ],
      },
    ],
  },
  {
    id: 106,
    title: 'Trắc nghiệm Cấu trúc dữ liệu & Giải thuật (SWP/CSD)',
    subjectId: 5,
    subjectName: 'Tin học',
    gradeLevelId: 13,
    gradeLevelName: 'Đại học · Năm 1',
    paperSize: 'A4',
    durationMinutes: 60,
    questionCount: 40,
    attemptCount: 189,
    lecturerName: 'TS. Trần Quốc Bảo',
    hasAnswerKey: true,
    questions: [
      {
        id: 1,
        content:
          'Câu 1: Độ phức tạp thời gian trung bình của thuật toán tìm kiếm nhị phân (Binary Search) là?',
        options: [
          { optionLabel: 'A', content: 'O(1)' },
          { optionLabel: 'B', content: 'O(log n)', isCorrect: true },
          { optionLabel: 'C', content: 'O(n)' },
          { optionLabel: 'D', content: 'O(n log n)' },
        ],
      },
      {
        id: 2,
        content: 'Câu 2: Cấu trúc dữ liệu nào hoạt động theo nguyên tắc LIFO (Last In, First Out)?',
        options: [
          { optionLabel: 'A', content: 'Queue' },
          { optionLabel: 'B', content: 'Stack', isCorrect: true },
          { optionLabel: 'C', content: 'Linked List' },
          { optionLabel: 'D', content: 'Hash Table' },
        ],
      },
    ],
  },
];

export const PUBLIC_COLLECTIONS: PublicCollection[] = [
  {
    id: 1,
    title: 'Bộ 5 đề ôn thi Giữa kỳ I — Toán 10',
    description: 'Tổng hợp đề kiểm tra 15p và 45p chương Hàm số & Vectơ.',
    subjectName: 'Toán học',
    gradeLevelName: 'Lớp 10A',
    lecturerName: 'TS. Nguyễn Minh Tuấn',
    examIds: [101, 102, 105],
  },
];

export function findPublicExam(id: number): PublicExam {
  return PUBLIC_EXAMS.find((e) => e.id === id) ?? PUBLIC_EXAMS[0];
}

export function findPublicCollection(id: number): PublicCollection {
  return PUBLIC_COLLECTIONS.find((c) => c.id === id) ?? PUBLIC_COLLECTIONS[0];
}
