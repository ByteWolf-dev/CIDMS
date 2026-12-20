import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { DocumentVersion, IntegrityResult } from '../models/document';
import { PagedResult } from '../models/paged-result';

@Injectable({ providedIn: 'root' })
export class VersionService {
  private readonly http = inject(HttpClient);

  getPending(page: number, pageSize: number): Observable<PagedResult<DocumentVersion>> {
    return this.http.get<PagedResult<DocumentVersion>>('/api/versions/pending', {
      params: { page, pageSize },
    });
  }

  checkIntegrity(id: string): Observable<IntegrityResult> {
    return this.http.get<IntegrityResult>(`/api/versions/${id}/integrity`);
  }

  submit(version: DocumentVersion): Observable<DocumentVersion> {
    return this.post(version, 'submit', {});
  }

  approve(version: DocumentVersion): Observable<DocumentVersion> {
    return this.post(version, 'approve', {});
  }

  reject(version: DocumentVersion, reason: string): Observable<DocumentVersion> {
    return this.post(version, 'reject', { reason });
  }

  private post(
    version: DocumentVersion,
    action: string,
    body: object,
  ): Observable<DocumentVersion> {
    return this.http.post<DocumentVersion>(`/api/versions/${version.id}/${action}`, {
      ...body,
      rowVersion: version.rowVersion,
    });
  }
}
