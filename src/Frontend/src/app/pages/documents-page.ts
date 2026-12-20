import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';
import { Subscription, debounceTime } from 'rxjs';
import { StatusLabel } from '../components/status-label';
import { UploadDocumentDialog } from '../components/upload-document-dialog';
import { DocumentDetails, DocumentListItem, StatusCount, VersionStatus } from '../models/document';
import { CategoryService } from '../services/category.service';
import { DocumentService } from '../services/document.service';
import { NotificationService } from '../services/notification.service';

@Component({
  selector: 'app-documents-page',
  imports: [
    DatePipe,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatPaginatorModule,
    MatSelectModule,
    MatSortModule,
    MatTableModule,
    ReactiveFormsModule,
    RouterLink,
    StatusLabel,
  ],
  templateUrl: './documents-page.html',
  styleUrl: './documents-page.scss',
})
export class DocumentsPage {
  private readonly documents = inject(DocumentService);
  private readonly notifications = inject(NotificationService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  protected readonly columns = ['title', 'category', 'owner', 'version', 'status', 'updated'];
  protected readonly statuses: VersionStatus[] = ['Draft', 'PendingReview', 'Approved', 'Rejected'];
  protected readonly categories = toSignal(inject(CategoryService).getAll(), { initialValue: [] });
  protected readonly items = signal<DocumentListItem[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly counts = signal<StatusCount[]>([]);
  protected readonly loading = signal(true);
  protected readonly filters = inject(NonNullableFormBuilder).group({
    search: '',
    categoryId: '',
    status: '',
  });
  protected readonly paging = signal({ page: 1, pageSize: 20 });
  private sorting = { sortBy: 'updated', sortDescending: true };
  private request?: Subscription;

  constructor() {
    this.filters.valueChanges
      .pipe(debounceTime(300), takeUntilDestroyed())
      .subscribe(() => this.loadFirstPage());
    this.load();
  }

  protected load(): void {
    this.request?.unsubscribe(); // an older, slower answer must not replace a newer one
    this.loading.set(true);
    this.request = this.documents
      .getPage({ ...this.filters.getRawValue(), ...this.sorting, ...this.paging() })
      .subscribe({
        next: (result) => {
          this.items.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: (error) => {
          this.loading.set(false);
          this.notifications.error(error, () => this.load());
        },
      });
    this.documents
      .getStatusCounts()
      .subscribe({ next: (counts) => this.counts.set(counts), error: () => {} });
  }

  protected countOf(status: VersionStatus): number {
    return this.counts().find((entry) => entry.status === status)?.count ?? 0;
  }

  protected sort(sort: Sort): void {
    this.sorting = { sortBy: sort.active, sortDescending: sort.direction === 'desc' };
    this.loadFirstPage();
  }

  protected changePage(event: PageEvent): void {
    this.paging.set({ page: event.pageIndex + 1, pageSize: event.pageSize });
    this.load();
  }

  protected upload(): void {
    this.dialog
      .open(UploadDocumentDialog)
      .afterClosed()
      .subscribe((created?: DocumentDetails) => {
        if (created) {
          this.notifications.success('Document uploaded as a draft.');
          this.router.navigate(['/documents', created.id]);
        }
      });
  }

  private loadFirstPage(): void {
    this.paging.update((paging) => ({ ...paging, page: 1 }));
    this.load();
  }
}
