import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { getErrorMessage } from '../api-error';
import { PAGE_URLS } from '../page-urls';
import { RepositoryGallery } from '../repositories/repository-gallery';
import { BookmarksService } from './bookmarks-service';

@Component({
  selector: 'app-bookmarks-page',
  imports: [MatButtonModule, MatProgressBarModule, RepositoryGallery, RouterLink],
  templateUrl: './bookmarks-page.html',
  styleUrl: './bookmarks-page.scss',
})
export class BookmarksPage {
  private readonly bookmarksService = inject(BookmarksService);

  protected readonly pages = PAGE_URLS;
  protected readonly bookmarks = this.bookmarksService.bookmarks;
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal('');

  constructor() {
    this.bookmarksService
      .load()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: () => this.isLoading.set(false),
        error: (error: HttpErrorResponse) => {
          this.errorMessage.set(getErrorMessage(error));
          this.isLoading.set(false);
        },
      });
  }
}
