import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { STUDENT_EXAMS, findStudentCollection } from '../../models/student.mock';

@Component({
  selector: 'ef-student-collection-detail',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './collection-detail.html',
  styleUrl: './collection-detail.css',
})
export class StudentCollectionDetailPage {
  private readonly route = inject(ActivatedRoute);

  private readonly collectionId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 1)),
    { initialValue: 1 },
  );

  protected readonly collection = computed(() => findStudentCollection(this.collectionId()));
  protected readonly exams = computed(() => {
    const ids = this.collection().examIds;
    return STUDENT_EXAMS.filter((e) => ids.includes(e.id));
  });
}
