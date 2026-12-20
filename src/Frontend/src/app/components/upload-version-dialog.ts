import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { DocumentDetails } from '../models/document';
import { DocumentService } from '../services/document.service';
import { FilePicker } from './file-picker';
import { FormDialog } from './form-dialog';

@Component({
  selector: 'app-upload-version-dialog',
  imports: [
    FilePicker,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    ReactiveFormsModule,
  ],
  template: `
    <h2 mat-dialog-title>Upload new version</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="dialog-form">
        <p class="muted">The new file becomes a draft. Existing versions stay unchanged.</p>
        <mat-form-field>
          <mat-label>What has changed?</mat-label>
          <textarea
            matInput
            formControlName="changeDescription"
            maxlength="500"
            rows="2"
          ></textarea>
          <mat-error>A change description is required.</mat-error>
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
export class UploadVersionDialog extends FormDialog {
  private readonly documents = inject(DocumentService);
  private readonly document = inject<DocumentDetails>(MAT_DIALOG_DATA);

  protected readonly file = signal<File | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    changeDescription: ['', [Validators.required, Validators.pattern(/\S/)]],
  });

  protected save(): void {
    const { changeDescription } = this.form.getRawValue();
    this.send(this.documents.addVersion(this.document.id, changeDescription, this.file()!));
  }
}
