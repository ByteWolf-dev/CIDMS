import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { ReviewActions } from '../components/review-actions';
import { DocumentVersion } from '../models/document';
import { NotificationService } from '../services/notification.service';
import { VersionService } from '../services/version.service';

@Component({
  selector: 'app-review-page',
  imports: [DatePipe, MatPaginatorModule, MatTableModule, ReviewActions, RouterLink],
  template: `
    <div class="page-header"><h1>Review queue</h1></div>
    <section class="panel">
      <table mat-table [dataSource]="items()">
        <ng-container matColumnDef="document">
          <th mat-header-cell *matHeaderCellDef>Document</th>
          <td mat-cell *matCellDef="let row">
            <a [routerLink]="['/documents', row.documentId]">{{ row.documentTitle }}</a>
            <div class="muted">Version {{ row.versionNumber }}: {{ row.changeDescription }}</div>
          </td>
        </ng-container>
        <ng-container matColumnDef="uploaded">
          <th mat-header-cell *matHeaderCellDef>Uploaded</th>
          <td mat-cell *matCellDef="let row">
            {{ row.uploadedByName }}<br />{{ row.uploadedAtUtc | date: 'dd.MM.yyyy HH:mm' }}
          </td>
        </ng-container>
        <ng-container matColumnDef="file">
          <th mat-header-cell *matHeaderCellDef>File</th>
          <td mat-cell *matCellDef="let row">
            <a [href]="'/api/versions/' + row.id + '/preview'" target="_blank" rel="noopener">{{
              row.fileName
            }}</a>
          </td>
        </ng-container>
        <ng-container matColumnDef="actions">
          <th mat-header-cell *matHeaderCellDef>Decision</th>
          <td mat-cell *matCellDef="let row">
            <app-review-actions [version]="row" (changed)="load()" />
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
        <tr *matNoDataRow>
          <td class="empty" [attr.colspan]="columns.length">
            {{ loading() ? 'Loading…' : 'Nothing is waiting for review.' }}
          </td>
        </tr>
      </table>
      <mat-paginator
        [length]="totalCount()"
        [pageIndex]="page() - 1"
        [pageSize]="pageSize"
        hidePageSize
        (page)="changePage($event)"
      />
    </section>
  `,
})
export class ReviewPage {
  private readonly versions = inject(VersionService);
  private readonly notifications = inject(NotificationService);

  protected readonly columns = ['document', 'uploaded', 'file', 'actions'];
  protected readonly pageSize = 20;
  protected readonly page = signal(1);
  protected readonly items = signal<DocumentVersion[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.versions.getPending(this.page(), this.pageSize).subscribe({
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
  }

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
    this.load();
  }
}
