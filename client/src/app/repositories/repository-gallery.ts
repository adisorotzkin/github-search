import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input } from '@angular/core';
import { ErrorBar } from '../api-error';
import { BookmarksService } from '../bookmarks/bookmarks-service';
import { Repository } from './repository';
import { RepositoryCard } from './repository-card';

/** A grid of repository cards with working bookmark buttons. Both pages use it. */
@Component({
  selector: 'app-repository-gallery',
  imports: [RepositoryCard],
  templateUrl: './repository-gallery.html',
  styleUrl: './repository-gallery.scss',
})
export class RepositoryGallery {
  private readonly errorBar = inject(ErrorBar);
  protected readonly bookmarks = inject(BookmarksService);

  readonly repositories = input.required<readonly Repository[]>();

  protected toggleBookmark(repository: Repository): void {
    this.bookmarks
      .toggle(repository)
      .subscribe({ error: (error: HttpErrorResponse) => this.errorBar.show(error) });
  }
}
