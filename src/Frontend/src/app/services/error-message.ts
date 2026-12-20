import { HttpErrorResponse } from '@angular/common/http';

/** Turns an API error (ProblemDetails) into one readable text. */
export function errorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'An unexpected error occurred.';
  }
  if (error.status === 0) {
    return 'The server cannot be reached.';
  }
  if (error.error?.errors) {
    return Object.values<string[]>(error.error.errors).flat().join(' ');
  }
  return error.error?.detail ?? error.error?.title ?? 'The request failed.';
}
