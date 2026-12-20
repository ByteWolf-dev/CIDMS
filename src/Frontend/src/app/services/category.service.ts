import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { Category } from '../models/category';
import { PagedResult } from '../models/paged-result';

@Injectable({ providedIn: 'root' })
export class CategoryService {
  private readonly http = inject(HttpClient);

  getPage(page: number, pageSize: number): Observable<PagedResult<Category>> {
    return this.http.get<PagedResult<Category>>('/api/categories', { params: { page, pageSize } });
  }

  /** For select boxes. shortcut: shows the first 100 categories, add a search field when there are more. */
  getAll(): Observable<Category[]> {
    return this.getPage(1, 100).pipe(map((result) => result.items));
  }

  create(value: { name: string; description: string }): Observable<Category> {
    return this.http.post<Category>('/api/categories', value);
  }

  update(category: Category, value: { name: string; description: string }): Observable<Category> {
    return this.http.put<Category>(`/api/categories/${category.id}`, {
      ...value,
      rowVersion: category.rowVersion,
    });
  }

  delete(category: Category): Observable<void> {
    const token = encodeURIComponent(category.rowVersion);
    return this.http.delete<void>(`/api/categories/${category.id}?rowVersion=${token}`);
  }
}
