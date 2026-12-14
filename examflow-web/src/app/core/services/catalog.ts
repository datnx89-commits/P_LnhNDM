import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';

export interface SubjectOption {
  id: number;
  code: string | null;
  name: string;
}

export interface GradeLevelOption {
  id: number;
  name: string;
  sortOrder: number;
}

export interface CatalogMetadata {
  subjects: SubjectOption[];
  gradeLevels: GradeLevelOption[];
}

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly http = inject(HttpClient);

  getMetadata(): Observable<CatalogMetadata> {
    return this.http.get<CatalogMetadata>(`${environment.apiBaseUrl}/catalog/metadata`);
  }
}
