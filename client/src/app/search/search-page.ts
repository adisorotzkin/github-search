import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, Observable, of, Subject, switchMap } from 'rxjs';
import { ErrorBar, getErrorMessage } from '../api-error';
import { BookmarksService } from '../bookmarks/bookmarks-service';
import { RepositoryGallery } from '../repositories/repository-gallery';
import { SearchResult, SearchService } from './search-service';

/** The name of the keyword in the address, as in /?q=calendar. */
const KEYWORD_PARAM = 'q';

/** The server rejects anything longer. */
const MAX_KEYWORD_LENGTH = 256;

@Component({
  selector: 'app-search-page',
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    RepositoryGallery,
  ],
  templateUrl: './search-page.html',
  styleUrl: './search-page.scss',
})
export class SearchPage {
  private readonly searchService = inject(SearchService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly errorBar = inject(ErrorBar);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    // The pattern asks for at least one character that is not a space.
    keyword: ['', [Validators.required, Validators.pattern(/\S/)]],
  });

  protected readonly maxKeywordLength = MAX_KEYWORD_LENGTH;
  protected readonly result = signal<SearchResult | null>(null);
  protected readonly isLoading = signal(false);
  protected readonly errorMessage = signal('');

  private readonly searches = new Subject<string>();

  constructor() {
    // Shows which of the results are already saved.
    inject(BookmarksService)
      .load()
      .pipe(takeUntilDestroyed())
      .subscribe({ error: (error: HttpErrorResponse) => this.errorBar.show(error) });

    // switchMap cancels the previous search, so an old answer never replaces a newer one.
    this.searches
      .pipe(
        switchMap((keyword) => this.search(keyword)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.result.set(result);
        this.isLoading.set(false);
      });

    // The keyword is kept in the address, so refresh, back and shared links repeat the search.
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const keyword = params.get(KEYWORD_PARAM) ?? '';
      this.form.reset({ keyword });
      this.searches.next(keyword);
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      return;
    }

    const keyword = this.form.getRawValue().keyword.trim();

    if (keyword === this.route.snapshot.queryParamMap.get(KEYWORD_PARAM)) {
      // The address does not change, so search again directly. Useful after an error.
      this.searches.next(keyword);
    } else {
      this.router.navigate([], { queryParams: { [KEYWORD_PARAM]: keyword } });
    }
  }

  /** Returns null when there is nothing to show. */
  private search(keyword: string): Observable<SearchResult | null> {
    this.errorMessage.set('');
    this.isLoading.set(keyword !== '');

    // For example, after going back from the results to the empty page.
    if (!keyword) {
      return of(null);
    }

    return this.searchService.search(keyword).pipe(
      catchError((error: HttpErrorResponse) => {
        this.errorMessage.set(getErrorMessage(error));
        return of(null);
      }),
    );
  }
}
