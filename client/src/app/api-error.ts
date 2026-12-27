import { HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

export const LOGIN_EXPIRED_MESSAGE = 'Your login has expired. Please log in again.';
export const SERVER_UNAVAILABLE_MESSAGE = 'The server is not available. Please try again later.';

const ERROR_DURATION_MS = 6000;

/** Our API explains every error in "detail". Without it, the server itself did not answer. */
export function getErrorMessage(error: HttpErrorResponse): string {
  if (error.status === 401) {
    return LOGIN_EXPIRED_MESSAGE;
  }

  return error.error?.detail ?? SERVER_UNAVAILABLE_MESSAGE;
}

/** Shows an error in a small bar at the bottom of the screen, without hiding the page. */
@Injectable({ providedIn: 'root' })
export class ErrorBar {
  private readonly snackBar = inject(MatSnackBar);

  show(error: HttpErrorResponse): void {
    this.snackBar.open(getErrorMessage(error), 'Close', { duration: ERROR_DURATION_MS });
  }
}
