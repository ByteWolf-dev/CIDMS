import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { errorMessage } from './error-message';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string): void {
    this.snackBar.open(message, 'Close', { duration: 4000 });
  }

  /** On a conflict (409) the user is asked to reload instead of overwriting newer data. */
  error(error: unknown, reload: () => void): void {
    const isConflict = error instanceof HttpErrorResponse && error.status === 409;
    const message = this.snackBar.open(errorMessage(error), isConflict ? 'Reload' : 'Close');
    if (isConflict) {
      message.onAction().subscribe(reload);
    }
  }
}
