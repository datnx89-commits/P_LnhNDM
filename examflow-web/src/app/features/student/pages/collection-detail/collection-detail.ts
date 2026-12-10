import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { STUDENT_EXAMS, findStudentCollection } from '../../models/student.mock';
import { StudentLibraryApiService } from '../../services/student-library';

export interface CollectionDetailVm {
  id: number;
  title: string;
  lecturerName: string;
  subjectName: string;
  gradeLevelName: string;
}

export interface CollectionExamRowVm {
  id: number;
  title: string;
  hasAnswerKey: boolean;
  questionCount: number;
}

@Component({
  selector: 'ef-student-collection-detail',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './collection-detail.html',
  styleUrl: './collection-detail.css',
})
export class StudentCollectionDetailPage {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(StudentLibraryApiService);

  private readonly collectionId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 1)),
    { initialValue: 1 },
  );

  private readonly apiCollection = signal<CollectionDetailVm | null>(null);
  private readonly apiExams = signal<CollectionExamRowVm[] | null>(null);

  protected readonly collection = computed<CollectionDetailVm>(() => {
    const live = this.apiCollection();
    if (live !== null) return live;
    const mock = findStudentCollection(this.collectionId());
    return {
      id: mock.id,
      title: mock.title,
      lecturerName: mock.lecturerName,
      subjectName: mock.subjectName,
      gradeLevelName: mock.gradeLevelName,
    };
  });

  protected readonly exams = computed<CollectionExamRowVm[]>(() => {
    const live = this.apiExams();
    if (live !== null) return live;
    const mock = findStudentCollection(this.collectionId());
    return STUDENT_EXAMS.filter((e) => mock.examIds.includes(e.id));
  });

  constructor() {
    effect(() => {
      const id = this.collectionId();
      this.api.getCollectionDetail(id).subscribe({
        next: (res) => {
          this.apiCollection.set({
            id: res.id,
            title: res.title,
            lecturerName: res.lecturerName,
            subjectName: res.subjectName,
            gradeLevelName: res.gradeLevelName ?? 'Chung',
          });
          this.apiExams.set(
            res.exams.map((e) => ({
              id: e.id,
              title: e.title,
              hasAnswerKey: e.hasAnswerKey,
              questionCount: e.questionCount,
            })),
          );
        },
        error: () => {
          this.apiCollection.set(null);
          this.apiExams.set(null);
        },
      });
    });
  }
}
