import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { environment } from '@env/environment';
import { catchError, of, tap } from 'rxjs';

export interface CatalogSubject {
  id: number;
  code?: string | null;
  name: string;
}

export interface CatalogGradeLevel {
  id: number;
  name: string;
  sortOrder: number;
}

export interface CatalogMetadataResponse {
  subjects: CatalogSubject[];
  gradeLevels: CatalogGradeLevel[];
}

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly http = inject(HttpClient);
  private readonly _subjects = signal<CatalogSubject[]>([]);
  private readonly _gradeLevels = signal<CatalogGradeLevel[]>([]);
  private loaded = false;

  readonly subjects = this._subjects.asReadonly();
  readonly gradeLevels = this._gradeLevels.asReadonly();

  loadMetadata(fallbackSubjects: CatalogSubject[] = [], fallbackGrades: CatalogGradeLevel[] = []): void {
    if (this.loaded) {
      return;
    }

    this.http
      .get<CatalogMetadataResponse>(`${environment.apiBaseUrl}/catalog/metadata`)
      .pipe(
        tap((data) => {
          this._subjects.set(data.subjects);
          this._gradeLevels.set(data.gradeLevels);
          this.loaded = true;
        }),
        catchError(() => {
          if (this._subjects().length === 0 && fallbackSubjects.length > 0) {
            this._subjects.set(fallbackSubjects);
          }
          if (this._gradeLevels().length === 0 && fallbackGrades.length > 0) {
            this._gradeLevels.set(fallbackGrades);
          }
          return of(null);
        }),
      )
      .subscribe();
  }
}
