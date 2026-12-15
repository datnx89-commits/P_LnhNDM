import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map, switchMap } from 'rxjs';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { PublicCollectionDetail, PublicLibraryApiService } from '../../services/public-library-api';

@Component({
  selector: 'ef-library-collection-detail-page',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './library-collection-detail.html',
  styleUrl: './library-collection-detail.css',
})
export class LibraryCollectionDetailPage implements OnInit {
  private readonly api = inject(PublicLibraryApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly detail = signal<PublicCollectionDetail | null>(null);
  protected readonly loading = signal(true);

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        map((p) => Number(p.get('id'))),
        switchMap((id) => {
          this.loading.set(true);
          return this.api.getCollectionDetail(id);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => {
          this.detail.set(data);
          this.loading.set(false);
        },
        error: () => {
          this.detail.set(null);
          this.loading.set(false);
        },
      });
  }
}
