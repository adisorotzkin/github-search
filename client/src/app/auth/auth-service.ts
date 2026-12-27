import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { API_URLS } from '../api-urls';

/** The answer of POST /api/auth/login. */
interface AccessToken {
  token: string;
  expiresAtUtc: string;
}

/** The logged-in user, as kept in the browser. */
interface LoginSession {
  username: string;
  token: string;
  expiresAtUtc: string;
}

const STORAGE_KEY = 'github-search.login';

/** Logs the user in and out, and keeps the token. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal(readSavedSession());

  /** The name of the logged-in user, or null when nobody is logged in. */
  readonly username = computed(() => this.session()?.username ?? null);

  get token(): string | null {
    return this.session()?.token ?? null;
  }

  isLoggedIn(): boolean {
    const session = this.session();
    return session !== null && !isExpired(session);
  }

  login(username: string, password: string): Observable<AccessToken> {
    return this.http
      .post<AccessToken>(API_URLS.login, { username, password })
      .pipe(tap((accessToken) => this.saveSession({ username, ...accessToken })));
  }

  logout(): void {
    sessionStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
  }

  private saveSession(session: LoginSession): void {
    // sessionStorage survives a page refresh and is cleared when the tab is closed.
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    this.session.set(session);
  }
}

/** Restores the login after a page refresh. */
function readSavedSession(): LoginSession | null {
  try {
    const session = JSON.parse(
      sessionStorage.getItem(STORAGE_KEY) ?? 'null',
    ) as LoginSession | null;
    return session && !isExpired(session) ? session : null;
  } catch {
    // The saved text is damaged. Logging in again replaces it.
    return null;
  }
}

function isExpired(session: LoginSession): boolean {
  // A missing or damaged date is not later than now, so it also counts as expired.
  const isStillValid = Date.parse(session.expiresAtUtc) > Date.now();
  return !isStillValid;
}
