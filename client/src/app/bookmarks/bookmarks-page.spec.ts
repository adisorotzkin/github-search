import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { BookmarksPage } from './bookmarks-page';

const CALENDAR = {
  id: 1,
  name: 'calendar',
  html_url: 'https://github.com/owner/calendar',
  owner: { login: 'owner', avatar_url: 'avatar.png' },
};

describe('BookmarksPage', () => {
  let fixture: ComponentFixture<BookmarksPage>;
  let server: HttpTestingController;
  let page: HTMLElement;

  beforeEach(() => {
    sessionStorage.setItem(
      'github-search.login',
      JSON.stringify({ username: 'demo1', token: 'token', expiresAtUtc: '2999-01-01' }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });

    server = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(BookmarksPage);
    page = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => server.verify());

  it('shows the saved repositories, and removes a card when its bookmark is removed', async () => {
    server.expectOne('/api/bookmarks').flush([CALENDAR, { ...CALENDAR, id: 2, name: 'clock' }]);
    await fixture.whenStable();
    expect(page.querySelectorAll('app-repository-card').length).toBe(2);

    page.querySelector<HTMLButtonElement>('app-repository-card button')?.click();
    server.expectOne({ method: 'DELETE', url: '/api/bookmarks/1' }).flush(null);
    await fixture.whenStable();

    expect(page.textContent).not.toContain('calendar');
    expect(page.textContent).toContain('clock');
  });

  it('explains how to save when the list is empty', async () => {
    server.expectOne('/api/bookmarks').flush([]);
    await fixture.whenStable();

    expect(page.textContent).toContain('Nothing saved yet');
  });

  it('shows an error, and not an empty list, when loading fails', async () => {
    server.expectOne('/api/bookmarks').flush(null, { status: 502, statusText: 'Bad Gateway' });
    await fixture.whenStable();

    expect(page.textContent).toContain('The server is not available');
    expect(page.textContent).not.toContain('Nothing saved yet');
  });
});
