import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SessionService } from '@core/services/session';
import { EfIcon, EfIconName } from '@shared/components/ef-icon/ef-icon';
import { PublicExamSummary, PublicLibraryApiService } from '../../services/public-library-api';

interface QuickChip {
  route: string;
  icon: EfIconName;
  title: string;
  meta: string;
}

interface ToolCard {
  route: string;
  role: 'lecturer' | 'student';
  roleLabel: string;
  tag: string;
  title: string;
  desc: string;
  cta: string;
  keywords: string;
  previewTone: 'sky' | 'amber' | 'emerald' | 'pink';
  miniHeader: string;
  miniHeaderColor: string;
  miniLines: { width: string; bg?: string }[];
}

interface ParsedQuestion {
  stem: string;
  options: { text: string; isCorrect: boolean }[];
}

const DEFAULT_SAMPLE_TEXT = `Câu 1: Đỉnh của parabol y = x^2 - 4x + 3 có tọa độ là?
A. I(2; 1)
*B. I(2; -1)
C. I(-2; 15)
D. I(4; 3)

Câu 2: Hàm số y = -2x^2 + 4x + 1 đồng biến trên khoảng nào?
*A. (-∞; 1)
B. (1; +∞)
C. (-∞; 2)
D. (2; +∞)`;

function normalizeText(value: string): string {
  return value
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd');
}

@Component({
  selector: 'ef-home-page',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class HomePage implements OnInit {
  protected readonly session = inject(SessionService);
  private readonly publicLibraryApi = inject(PublicLibraryApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly searchQuery = signal('');
  protected readonly activeRole = signal<'all' | 'lecturer' | 'student'>('all');
  protected readonly liveSource = signal(DEFAULT_SAMPLE_TEXT);

  protected readonly publicExams = signal<PublicExamSummary[]>([]);

  ngOnInit(): void {
    this.publicLibraryApi
      .getExams({ page: 1, pageSize: 8 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => this.publicExams.set(res.items),
      });
  }

  protected readonly quickChips: QuickChip[] = [
    {
      route: '/lecturer/exams/new',
      icon: 'file-text',
      title: 'Soạn đề & Xuất PDF',
      meta: 'Giảng viên · Khổ A4 / A5 / B5',
    },
    {
      route: '/lecturer/collections',
      icon: 'layers',
      title: 'Trộn mã đề & Bộ đề',
      meta: 'Giảng viên · Đảo câu & đáp án',
    },
    {
      route: '/library',
      icon: 'book',
      title: 'Thư viện đề công khai',
      meta: 'Công khai · Xem đề & Tải PDF',
    },
    {
      route: '/student/offline-check',
      icon: 'qr',
      title: 'Quét QR / Dò đáp án',
      meta: 'Sinh viên · Đối chiếu đề giấy',
    },
  ];

  protected readonly tools: ToolCard[] = [
    {
      route: '/lecturer/exams/new',
      role: 'lecturer',
      roleLabel: 'Giảng viên',
      tag: 'PDF',
      title: 'Soạn đề & Live PDF Preview',
      desc: 'Dán văn bản thô hoặc nhập .docx/.txt, tự tách câu hỏi và xem trước bản in chuẩn A4/A5/B5.',
      cta: 'Mở trình soạn đề →',
      keywords: 'soan de text to pdf docx txt nhap de live preview a4 a5 b5',
      previewTone: 'sky',
      miniHeader: 'ĐỀ THI · A4',
      miniHeaderColor: '#00598a',
      miniLines: [{ width: '90%' }, { width: '72%' }, { width: '82%' }],
    },
    {
      route: '/lecturer/repository',
      role: 'lecturer',
      roleLabel: 'Giảng viên',
      tag: 'KHO ĐỀ',
      title: 'Kho đề & Cây thư mục',
      desc: 'Phân loại đề khoa học theo Môn học, Khối lớp và thư mục con; bật công khai hoặc lưu nháp.',
      cta: 'Mở kho đề cá nhân →',
      keywords: 'kho de thu muc mon hoc khoi lop quan ly tai lieu tim kiem',
      previewTone: 'amber',
      miniHeader: 'MÔN → LỚP',
      miniHeaderColor: '#b45309',
      miniLines: [{ width: '85%', bg: '#fcd34d' }, { width: '65%' }, { width: '75%' }],
    },
    {
      route: '/lecturer/collections',
      role: 'lecturer',
      roleLabel: 'Giảng viên',
      tag: 'BỘ ĐỀ',
      title: 'Trộn mã đề & Bộ đề',
      desc: 'Gom nhóm bài kiểm tra và sinh nhiều mã đề trộn thứ tự câu hỏi kèm bảng đáp án chuẩn.',
      cta: 'Quản lý bộ đề →',
      keywords: 'tron de ma de bo de kiem tra dao cau hoi dap an',
      previewTone: 'emerald',
      miniHeader: 'MÃ ĐỀ 101–104',
      miniHeaderColor: '#059669',
      miniLines: [{ width: '88%', bg: '#6ee7b7' }, { width: '70%' }, { width: '80%' }],
    },
    {
      route: '/lecturer/answer-sheets',
      role: 'lecturer',
      roleLabel: 'Giảng viên',
      tag: 'OMR',
      title: 'Phiếu tô OMR & Mã QR',
      desc: 'Tạo phiếu trả lời trắc nghiệm đồng bộ số câu và gắn mã QR tra cứu đáp án nhanh.',
      cta: 'Tạo phiếu OMR →',
      keywords: 'phieu to omr trac nghiem ma qr cham giay in an',
      previewTone: 'pink',
      miniHeader: 'PHIẾU OMR · QR',
      miniHeaderColor: '#be185d',
      miniLines: [{ width: '78%', bg: '#f9a8d4' }, { width: '88%' }, { width: '68%' }],
    },
    {
      route: '/library',
      role: 'student',
      roleLabel: 'Sinh viên',
      tag: 'THƯ VIỆN',
      title: 'Thư viện đề công khai',
      desc: 'Tìm đề ôn tập theo Môn học, Khối lớp và tải bản PDF sạch không đáp án để tự luyện.',
      cta: 'Khám phá thư viện →',
      keywords: 'thu vien de cong khai tim kiem mon hoc khoi lop tai pdf mien phi',
      previewTone: 'emerald',
      miniHeader: 'THƯ VIỆN ĐỀ',
      miniHeaderColor: '#059669',
      miniLines: [{ width: '86%', bg: '#6ee7b7' }, { width: '76%' }, { width: '64%' }],
    },
    {
      route: '/student/library',
      role: 'student',
      roleLabel: 'Sinh viên',
      tag: 'ONLINE',
      title: 'Thi thử trực tuyến & Tự chấm',
      desc: 'Làm bài trắc nghiệm trực tiếp với bộ đếm giờ, nộp bài là có điểm và giải thích đáp án ngay.',
      cta: 'Vào phòng thi thử →',
      keywords: 'thi thu truc tuyen lam bai online tu cham diem dong ho',
      previewTone: 'sky',
      miniHeader: 'THI ONLINE',
      miniHeaderColor: '#00598a',
      miniLines: [{ width: '75%', bg: '#7dd3fc' }, { width: '90%' }, { width: '50%' }],
    },
    {
      route: '/student/offline-check',
      role: 'student',
      roleLabel: 'Sinh viên',
      tag: 'QR',
      title: 'Dò đáp án đề in giấy',
      desc: 'Làm xong trên giấy, nhập đáp án hoặc quét mã QR trên tờ đề để hệ thống chấm tự động.',
      cta: 'Dò đáp án ngay →',
      keywords: 'do dap an offline quet qr de giay cham diem tu luyen',
      previewTone: 'amber',
      miniHeader: 'DÒ ĐÁP ÁN QR',
      miniHeaderColor: '#b45309',
      miniLines: [{ width: '65%', bg: '#fcd34d' }, { width: '85%' }, { width: '72%' }],
    },
    {
      route: '/student/history',
      role: 'student',
      roleLabel: 'Sinh viên',
      tag: 'THỐNG KÊ',
      title: 'Lịch sử & Thống kê ôn tập',
      desc: 'Xem lại các lần làm bài, điểm số qua từng môn và danh sách đề thi đã đánh dấu lưu.',
      cta: 'Xem lịch sử làm bài →',
      keywords: 'lich su lam bai thong ke tien do diem so bookmark luu de',
      previewTone: 'emerald',
      miniHeader: 'TIẾN ĐỘ HỌC',
      miniHeaderColor: '#059669',
      miniLines: [
        { width: '60%', bg: '#34d399' },
        { width: '80%', bg: '#34d399' },
        { width: '92%', bg: '#34d399' },
      ],
    },
  ];

  protected readonly lecturerCount = this.tools.filter((t) => t.role === 'lecturer').length;
  protected readonly studentCount = this.tools.filter((t) => t.role === 'student').length;

  protected readonly filteredTools = computed(() => {
    const role = this.activeRole();
    const q = normalizeText(this.searchQuery().trim());
    return this.tools.filter((tool) => {
      if (role !== 'all' && tool.role !== role) return false;
      if (!q) return true;
      const hay = normalizeText(
        `${tool.title} ${tool.desc} ${tool.roleLabel} ${tool.tag} ${tool.keywords}`,
      );
      return hay.includes(q);
    });
  });

  protected readonly parsedPreview = computed<ParsedQuestion[]>(() => {
    const blocks = this.liveSource()
      .split(/\n\s*\n/)
      .map((b) => b.trim())
      .filter(Boolean);

    return blocks.map((block) => {
      const lines = block
        .split('\n')
        .map((l) => l.trim())
        .filter(Boolean);
      const [stem, ...rest] = lines;
      return {
        stem,
        options: rest.map((line) => {
          const isCorrect = line.startsWith('*');
          return {
            text: isCorrect ? line.slice(1).trim() : line,
            isCorrect,
          };
        }),
      };
    });
  });
}
