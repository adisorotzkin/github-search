import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../api-urls';
import { EXPIRED_PARAM, PAGE_URLS } from '../page-urls';
import { AuthService } from './auth-service';

/** Attaches the token to every request to our API. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.token;

  // Never send the token to any other server. The login request itself has no token yet.
  if (!token || !request.url.startsWith(API_BASE_URL)) {
    return next(request);
  }

  const authorized = request.clone({ setHeaders: { Authorization: `Bearer ${token}` } });

  return next(authorized).pipe(
    catchError((error: HttpErrorResponse) => {
      // The server no longer accepts the token, so the user has to log in again.
      if (error.status === 401) {
        auth.logout();
        router.navigate([PAGE_URLS.login], { queryParams: { [EXPIRED_PARAM]: true } });
      }

      return throwError(() => error);
    }),
  );
};
