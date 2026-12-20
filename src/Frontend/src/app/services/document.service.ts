import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AuditEntry,
  DocumentDetails,
  DocumentListItem,
  DocumentVersion,
  StatusCount,
} from '../models/document';
import { PagedResult } from '../models/paged-result';

export interface DocumentQuery {
  search: string;
  categoryId: string;
  status: string;
  sortBy: string;
  sortDescending: boolean;
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class DocumentService {
  private readonly http = inject(HttpClient);

  getPage(query: DocumentQuery): Observable<PagedResult<DocumentListItem>> {
    // Empty filters are left out of the URL.
    const params = Object.fromEntries(Object.entries(query).filter(([, value]) => value !== ''));
    return this.http.get<PagedResult<DocumentListItem>>('/api/documents', { params });
  }

  getStatusCounts(): Observable<StatusCount[]> {
    return this.http.get<StatusCount[]>('/api/documents/status-counts');
  }

  get(id: string): Observable<DocumentDetails> {
    return this.http.get<DocumentDetails>(`/api/documents/${id}`);
  }

  getVersions(id: string): Observable<DocumentVersion[]> {
    return this.http.get<DocumentVersion[]>(`/api/documents/${id}/versions`);
  }

  getAudit(id: string): Observable<AuditEntry[]> {
    return this.http.get<AuditEntry[]>(`/api/documents/${id}/audit`);
  }

  create(
    value: { title: string; categoryId: string; changeDescription: string },
    file: File,
  ): Observable<DocumentDetails> {
    const form = new FormData();
    form.append('title', value.title);
    form.append('categoryId', value.categoryId);
    form.append('changeDescription', value.changeDescription);
    form.append('file', file);
    return this.http.post<DocumentDetails>('/api/documents', form);
  }

  update(
    document: DocumentDetails,
    value: { title: string; categoryId: string },
  ): Observable<DocumentDetails> {
    return this.http.put<DocumentDetails>(`/api/documents/${document.id}`, {
      ...value,
      rowVersion: document.rowVersion,
    });
  }

  addVersion(
    documentId: string,
    changeDescription: string,
    file: File,
  ): Observable<DocumentVersion> {
    const form = new FormData();
    form.append('changeDescription', changeDescription);
    form.append('file', file);
    return this.http.post<DocumentVersion>(`/api/documents/${documentId}/versions`, form);
  }
}
