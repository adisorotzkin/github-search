import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URLS } from '../api-urls';
import { Repository } from '../repositories/repository';

/** The answer of a search, in GitHub's own format. */
export interface SearchResult {
  /** How many repositories match. GitHub returns only the first ones in "items". */
  total_count: number;
  items: Repository[];
}

/** Searches GitHub through our server. */
@Injectable({ providedIn: 'root' })
export class SearchService {
  private readonly http = inject(HttpClient);

  search(keyword: string): Observable<SearchResult> {
    return this.http.get<SearchResult>(API_URLS.search, { params: { q: keyword } });
  }
}
