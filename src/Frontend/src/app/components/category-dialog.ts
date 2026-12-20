import { Component, inject } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Category } from '../models/category';
import { CategoryService } from '../services/category.service';
import { FormDialog } from './form-dialog';

/** Adds a category, or edits the one passed as dialog data. */
@Component({
  selector: 'app-category-dialog',
  imports: [
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    ReactiveFormsModule,
  ],
  template: `
    <h2 mat-dialog-title>{{ category ? 'Edit category' : 'Add category' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="dialog-form">
        <mat-form-field>
          <mat-label>Name</mat-label>
          <input matInput formControlName="name" maxlength="100" />
          <mat-error>A name is required.</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Description</mat-label>
          <textarea matInput formControlName="description" maxlength="500" rows="2"></textarea>
        </mat-form-field>
        <p class="error" role="alert">{{ error() }}</p>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit" [disabled]="form.invalid || pending()">Save</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class CategoryDialog extends FormDialog {
  private readonly categories = inject(CategoryService);

  protected readonly category = inject<Category | null>(MAT_DIALOG_DATA);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: [this.category?.name ?? '', [Validators.required, Validators.pattern(/\S/)]],
    description: [this.category?.description ?? ''],
  });

  protected save(): void {
    const value = this.form.getRawValue();
    this.send(
      this.category ? this.categories.update(this.category, value) : this.categories.create(value),
    );
  }
}
