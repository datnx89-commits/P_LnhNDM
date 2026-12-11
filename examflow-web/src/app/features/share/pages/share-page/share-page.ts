import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';

interface SharedExamMeta {
  examId: number;
  title: string;
  subject: string;
  grade: string;
  lecturer: string;
  questionCount: number;
}

const SHARED_EXAMS_BY_SLUG: Record<string, SharedExamMeta> = {
  'ham-so-bac-hai-10a': {
    examId: 1,
    title: 'Kiểm tra 15 phút — Hàm số bậc hai',
    subject: 'Toán học',
    grade: 'Lớp 10A',
    lecturer: 'TS. Nguyễn Minh Tuấn',
    questionCount: 15,
  },
  'dong-luc-hoc-10a': {
    examId: 2,
    title: 'Đề kiểm tra 45 phút — Động lực học chất điểm',
    subject: 'Vật lý',
    grade: 'Lớp 10A',
    lecturer: 'ThS. Phạm Đức Huy',
    questionCount: 30,
  },
};

@Component({
  selector: 'ef-share-page',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './share-page.html',
  styleUrl: './share-page.css',
})
export class SharePage {
  private readonly route = inject(ActivatedRoute);

  protected readonly slug = toSignal(
    this.route.paramMap.pipe(map((p) => p.get('slug') || 'ham-so-bac-hai-10a')),
    { initialValue: 'ham-so-bac-hai-10a' },
  );

  protected readonly meta = computed(
    () => SHARED_EXAMS_BY_SLUG[this.slug()] ?? SHARED_EXAMS_BY_SLUG['ham-so-bac-hai-10a'],
  );
}
