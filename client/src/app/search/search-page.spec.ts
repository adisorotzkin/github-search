import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SearchPage } from './search-page';

const CALENDAR = {
  id: 1,
  name: 'calendar',
  html_url: 'https://github.com/owner/calendar',
  owner: { login: 'owner', avatar_url: 'avatar.png' },
  stargazers_count: 5,
};

describe('SearchPage', () => {
  let harness: RouterTestingHarness;
  let server: HttpTestingController;
  let page: HTMLElement;

  beforeEach(async () => {
    sessionStorage.setItem(
      'github-search.login',
      JSON.stringify({ username: 'demo1', token: 'token', expiresAtUtc: '2999-01-01' }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '', component: SearchPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });

    server = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create('/');
    page = harness.routeNativeElement as HTMLElement;
    server.expectOne('/api/bookmarks').flush([]);
  });

  afterEach(() => server.verify());

  async function submit(keyword: string): Promise<void> {
    const input = page.querySelector('input') as HTMLInputElement;
    input.value = keyword;
    input.dispatchEvent(new Event('input'));
    page.querySelector('form')?.dispatchEvent(new Event('submit'));
    await harness.fixture.whenStable();
  }

  function expectSearch(keyword: string) {
    return server.expectOne(
      ({ url, params }) => url === '/api/repositories/search' && params.get('q') === keyword,
    );
  }

  it('shows the name, the avatar and a link for each repository', async () => {
    await submit(' calendar ');
    expectSearch('calendar').flush({ total_count: 2000, items: [CALENDAR] });
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/?q=calendar');
    expect(page.textContent).toContain('Showing 1 of 2,000 repositories');
    expect(page.querySelector('img')?.getAttribute('src')).toBe('avatar.png');
    expect(page.querySelector('a')?.textContent).toBe('calendar');
    expect(page.querySelector('a')?.href).toBe('https://github.com/owner/calendar');
  });

  it('does not search for an empty keyword', async () => {
    await submit('   ');

    expect(page.textContent).toContain('Enter a keyword');
  });

  it('cancels the previous search when a new one starts', async () => {
    await submit('first');
    const firstSearch = expectSearch('first');
    await submit('second');

    expect(firstSearch.cancelled).toBe(true);
    expectSearch('second').flush({ total_count: 0, items: [] });
    await harness.fixture.whenStable();
    expect(page.textContent).toContain('No repositories found');
  });

  it('clears the results after going back to the page without a keyword', async () => {
    await submit('calendar');
    expectSearch('calendar').flush({ total_count: 1, items: [CALENDAR] });
    await harness.navigateByUrl('/');

    expect(page.querySelector('app-repository-card')).toBeNull();
    expect(page.querySelector('input')?.value).toBe('');
  });

  it('shows the error from the server, and can search again', async () => {
    await submit('calendar');
    expectSearch('calendar').flush(
      { detail: 'GitHub rate limit reached.' },
      { status: 429, statusText: 'Too Many Requests' },
    );
    await harness.fixture.whenStable();
    expect(page.textContent).toContain('GitHub rate limit reached.');

    await submit('calendar');
    expectSearch('calendar').flush({ total_count: 1, items: [CALENDAR] });
    await harness.fixture.whenStable();
    expect(page.textContent).not.toContain('GitHub rate limit reached.');
  });

  it('saves the entire repository, and removes it on a second click', async () => {
    await submit('calendar');
    expectSearch('calendar').flush({ total_count: 1, items: [CALENDAR] });
    await harness.fixture.whenStable();
    const bookmark = page.querySelector('app-repository-card button') as HTMLButtonElement;

    bookmark.click();
    const saveRequest = server.expectOne({ method: 'POST', url: '/api/bookmarks' });
    expect(saveRequest.request.body).toEqual(CALENDAR);
    saveRequest.flush(null);
    await harness.fixture.whenStable();
    expect(bookmark.getAttribute('aria-pressed')).toBe('true');

    bookmark.click();
    server.expectOne({ method: 'DELETE', url: '/api/bookmarks/1' }).flush(null);
    await harness.fixture.whenStable();
    expect(bookmark.getAttribute('aria-pressed')).toBe('false');
  });
});
