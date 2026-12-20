import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { DocumentDetails } from '../models/document';
import { CategoryService } from '../services/category.service';
import { DocumentService } from '../services/document.service';
import { FormDialog } from './form-dialog';

@Component({
  selector: 'app-edit-document-dialog',
  imports: [
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    ReactiveFormsModule,
  ],
  template: `
    <h2 mat-dialog-title>Edit document</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="dialog-form">
        <mat-form-field>
          <mat-label>Title</mat-label>
          <input matInput formControlName="title" maxlength="200" />
          <mat-error>A title is required.</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Category</mat-label>
          <mat-select formControlName="categoryId">
            @for (category of categories(); track category.id) {
              <mat-option [value]="category.id">{{ category.name }}</mat-option>
            }
          </mat-select>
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
export class EditDocumentDialog extends FormDialog {
  private readonly documents = inject(DocumentService);
  private readonly document = inject<DocumentDetails>(MAT_DIALOG_DATA);

  protected readonly categories = toSignal(inject(CategoryService).getAll(), { initialValue: [] });
  protected readonly form = inject(NonNullableFormBuilder).group({
    title: [this.document.title, [Validators.required, Validators.pattern(/\S/)]],
    categoryId: [this.document.categoryId, Validators.required],
  });

  protected save(): void {
    this.send(this.documents.update(this.document, this.form.getRawValue()));
  }
}
