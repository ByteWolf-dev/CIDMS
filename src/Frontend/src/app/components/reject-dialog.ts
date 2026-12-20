import { Component, inject } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { DocumentVersion } from '../models/document';
import { VersionService } from '../services/version.service';
import { FormDialog } from './form-dialog';

@Component({
  selector: 'app-reject-dialog',
  imports: [
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    ReactiveFormsModule,
  ],
  template: `
    <h2 mat-dialog-title>Reject version {{ version.versionNumber }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="dialog-form">
        <mat-form-field>
          <mat-label>Reason</mat-label>
          <textarea matInput formControlName="reason" maxlength="500" rows="3"></textarea>
          <mat-error>A reason is required.</mat-error>
        </mat-form-field>
        <p class="error" role="alert">{{ error() }}</p>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit" [disabled]="form.invalid || pending()">Reject</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class RejectDialog extends FormDialog {
  private readonly versions = inject(VersionService);

  protected readonly version = inject<DocumentVersion>(MAT_DIALOG_DATA);
  protected readonly form = inject(NonNullableFormBuilder).group({
    reason: ['', [Validators.required, Validators.pattern(/\S/)]],
  });

  protected save(): void {
    this.send(this.versions.reject(this.version, this.form.getRawValue().reason));
  }
}
