import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CategoryService } from '../services/category.service';
import { DocumentService } from '../services/document.service';
import { FilePicker } from './file-picker';
import { FormDialog } from './form-dialog';

@Component({
  selector: 'app-upload-document-dialog',
  imports: [
    FilePicker,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    ReactiveFormsModule,
  ],
  template: `
    <h2 mat-dialog-title>Upload document</h2>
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
          <mat-error>A category is required.</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Description of this version (optional)</mat-label>
          <input matInput formControlName="changeDescription" maxlength="500" />
        </mat-form-field>
        <app-file-picker [(file)]="file" />
        <p class="error" role="alert">{{ error() }}</p>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit" [disabled]="form.invalid || !file() || pending()">
          {{ pending() ? 'Uploading…' : 'Upload' }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
})
export class UploadDocumentDialog extends FormDialog {
  private readonly documents = inject(DocumentService);

  protected readonly categories = toSignal(inject(CategoryService).getAll(), { initialValue: [] });
  protected readonly file = signal<File | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    title: ['', [Validators.required, Validators.pattern(/\S/)]],
    categoryId: ['', Validators.required],
    changeDescription: [''],
  });

  protected save(): void {
    this.send(this.documents.create(this.form.getRawValue(), this.file()!));
  }
}
