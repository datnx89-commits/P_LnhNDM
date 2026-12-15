import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CatalogService, GradeLevelOption, SubjectOption } from '@core/services/catalog';
import {
  PublicCollectionSummary,
  PublicExamSummary,
  PublicLibraryApiService,
} from '../../services/public-library-api';

@Component({
  selector: 'ef-library-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './library.html',
  styleUrl: './library.css',
})
export class LibraryPage implements OnInit {
  private readonly api = inject(PublicLibraryApiService);
  private readonly catalogService = inject(CatalogService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly subjects = signal<SubjectOption[]>([]);
  protected readonly grades = signal<GradeLevelOption[]>([]);
  protected readonly exams = signal<PublicExamSummary[]>([]);
  protected readonly collections = signal<PublicCollectionSummary[]>([]);
  protected readonly loading = signal(true);

  protected readonly activeTab = signal<'exams' | 'collections'>('exams');
  protected readonly query = signal('');
  protected readonly selectedSubjectId = signal('');
  protected readonly selectedGradeId = signal('');

  ngOnInit(): void {
    this.catalogService
      .getMetadata()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (meta) => {
          this.subjects.set(meta.subjects);
          this.grades.set(meta.gradeLevels);
        },
      });
    this.applySearch();
  }

  protected applySearch(): void {
    const filters = {
      q: this.query().trim() || undefined,
      subjectId: this.selectedSubjectId() ? Number(this.selectedSubjectId()) : null,
      gradeLevelId: this.selectedGradeId() ? Number(this.selectedGradeId()) : null,
      page: 1,
      pageSize: 50,
    };

    this.loading.set(true);
    this.api
      .getExams(filters)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.exams.set(res.items);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });

    this.api
      .getCollections(filters)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => this.collections.set(res.items),
      });
  }
}
