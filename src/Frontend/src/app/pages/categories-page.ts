import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { CategoryDialog } from '../components/category-dialog';
import { Category } from '../models/category';
import { CategoryService } from '../services/category.service';
import { NotificationService } from '../services/notification.service';

@Component({
  selector: 'app-categories-page',
  imports: [MatButtonModule, MatPaginatorModule, MatTableModule],
  template: `
    <div class="page-header">
      <h1>Categories</h1>
      <button mat-flat-button type="button" (click)="openDialog(null)">Add category</button>
    </div>
    <section class="panel">
      <table mat-table [dataSource]="items()">
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef>Name</th>
          <td mat-cell *matCellDef="let row">{{ row.name }}</td>
        </ng-container>
        <ng-container matColumnDef="description">
          <th mat-header-cell *matHeaderCellDef>Description</th>
          <td mat-cell *matCellDef="let row">{{ row.description }}</td>
        </ng-container>
        <ng-container matColumnDef="actions">
          <th mat-header-cell *matHeaderCellDef>Actions</th>
          <td mat-cell *matCellDef="let row">
            <button
              mat-button
              type="button"
              [attr.aria-label]="'Edit ' + row.name"
              (click)="openDialog(row)"
            >
              Edit
            </button>
            <button
              mat-button
              type="button"
              [attr.aria-label]="'Delete ' + row.name"
              [disabled]="pending()"
              (click)="delete(row)"
            >
              Delete
            </button>
          </td>
        </ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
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
export class CategoriesPage {
  private readonly categories = inject(CategoryService);
  private readonly notifications = inject(NotificationService);
  private readonly dialog = inject(MatDialog);

  protected readonly columns = ['name', 'description', 'actions'];
  protected readonly pageSize = 20;
  protected readonly page = signal(1);
  protected readonly items = signal<Category[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly pending = signal(false);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.categories.getPage(this.page(), this.pageSize).subscribe({
      next: (result) => {
        this.items.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error) => this.notifications.error(error, () => this.load()),
    });
  }

  protected openDialog(category: Category | null): void {
    this.dialog
      .open(CategoryDialog, { data: category })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.notifications.success('Category saved.');
        }
        this.load();
      });
  }

  protected delete(category: Category): void {
    if (!confirm(`Delete the category "${category.name}"?`)) {
      return;
    }
    this.pending.set(true);
    this.categories.delete(category).subscribe({
      next: () => {
        this.pending.set(false);
        this.notifications.success('Category deleted.');
        this.load();
      },
      error: (error) => {
        this.pending.set(false);
        this.notifications.error(error, () => this.load());
      },
    });
  }

  protected changePage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
    this.load();
  }
}
