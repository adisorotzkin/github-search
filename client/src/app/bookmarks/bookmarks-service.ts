import { HttpClient } from '@angular/common/http';
import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { API_URLS } from '../api-urls';
import { AuthService } from '../auth/auth-service';
import { Repository } from '../repositories/repository';

/** The bookmarks of the logged-in user. The server keeps them, and this is the copy we show. */
@Injectable({ providedIn: 'root' })
export class BookmarksService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  private readonly saved = signal<Repository[]>([]);
  private readonly savedIds = computed(() => new Set(this.saved().map(({ id }) => id)));

  readonly bookmarks = this.saved.asReadonly();

  constructor() {
    // Forget the bookmarks on logout, so the next user never sees them.
    effect(() => {
      if (!this.auth.username()) {
        this.saved.set([]);
      }
    });
  }

  isBookmarked(repository: Repository): boolean {
    return this.savedIds().has(repository.id);
  }

  load(): Observable<Repository[]> {
    return this.http
      .get<Repository[]>(API_URLS.bookmarks)
      .pipe(tap((bookmarks) => this.saved.set(bookmarks)));
  }

  /** Saves the repository, or removes it if it is already saved. */
  toggle(repository: Repository): Observable<void> {
    return this.isBookmarked(repository) ? this.remove(repository) : this.add(repository);
  }

  // The screen changes only after the server confirms, so it always shows what is really saved.
  private add(repository: Repository): Observable<void> {
    return this.http
      .post<void>(API_URLS.bookmarks, repository)
      .pipe(tap(() => this.saved.update((saved) => [...without(saved, repository), repository])));
  }

  private remove(repository: Repository): Observable<void> {
    return this.http
      .delete<void>(`${API_URLS.bookmarks}/${repository.id}`)
      .pipe(tap(() => this.saved.update((saved) => without(saved, repository))));
  }
}

function without(repositories: Repository[], removed: Repository): Repository[] {
  return repositories.filter(({ id }) => id !== removed.id);
}
