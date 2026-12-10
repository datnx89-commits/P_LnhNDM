import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { findPublicCollection, PUBLIC_EXAMS } from '../../data/public-library.mock';

@Component({
  selector: 'ef-library-collection-detail-page',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './library-collection-detail.html',
  styleUrl: './library-collection-detail.css',
})
export class LibraryCollectionDetailPage {
  private readonly route = inject(ActivatedRoute);

  private readonly collectionId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 1)),
    {
      initialValue: 1,
    },
  );

  protected readonly collection = computed(() => findPublicCollection(this.collectionId()));
  protected readonly collectionExams = computed(() => {
    const ids = new Set(this.collection().examIds);
    return PUBLIC_EXAMS.filter((e) => ids.has(e.id));
  });
}
