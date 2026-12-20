import { Directive, inject, signal } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { errorMessage } from '../services/error-message';

/** Shared behaviour of all form dialogs: send the request, show errors, close with the result on success. */
@Directive()
export abstract class FormDialog {
  private readonly dialogRef = inject(MatDialogRef);

  protected readonly pending = signal(false);
  protected readonly error = signal('');

  protected send(request: Observable<unknown>): void {
    this.pending.set(true);
    this.error.set('');
    request.subscribe({
      next: (result) => this.dialogRef.close(result),
      error: (error) => {
        this.error.set(errorMessage(error));
        this.pending.set(false);
      },
    });
  }
}
