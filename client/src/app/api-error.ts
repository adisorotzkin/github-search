import { HttpErrorResponse } from '@angular/common/http';

/** Our API explains every error in "detail". Without it, the server itself did not answer. */
export function getErrorMessage(error: HttpErrorResponse): string {
  if (error.status === 401) {
    return 'Your login has expired. Please log in again.';
  }

  return error.error?.detail ?? 'The server is not available. Please try again later.';
}
