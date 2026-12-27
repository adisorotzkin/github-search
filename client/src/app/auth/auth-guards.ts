import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { PAGE_URLS } from '../page-urls';
import { AuthService } from './auth-service';

/** Opens a page only for logged-in users. Others are sent to the login page. */
export const loggedInGuard: CanActivateFn = () =>
  inject(AuthService).isLoggedIn() || inject(Router).createUrlTree([PAGE_URLS.login]);

/** Keeps logged-in users away from the login page, because they do not need it. */
export const loggedOutGuard: CanActivateFn = () =>
  !inject(AuthService).isLoggedIn() || inject(Router).createUrlTree([PAGE_URLS.search]);
