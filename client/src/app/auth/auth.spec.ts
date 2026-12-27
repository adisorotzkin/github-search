import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../app.routes';
import { authInterceptor } from './auth-interceptor';
import { AuthService } from './auth-service';

const IN_ONE_HOUR = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const ONE_HOUR_AGO = new Date(Date.now() - 60 * 60 * 1000).toISOString();

describe('Authentication', () => {
  let auth: AuthService;
  let http: HttpClient;
  let server: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpClient);
    server = TestBed.inject(HttpTestingController);
  });

  afterEach(() => server.verify());

  function logIn(expiresAtUtc = IN_ONE_HOUR): void {
    auth.login('demo1', 'password').subscribe();
    server.expectOne('/api/auth/login').flush({ token: 'my-token', expiresAtUtc });
  }

  it('remembers the user after a successful login', () => {
    logIn();

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.username()).toBe('demo1');
  });

  it('treats an expired login as logged out', () => {
    logIn(ONE_HOUR_AGO);

    expect(auth.isLoggedIn()).toBe(false);
  });

  it.each(['{broken', '{}', 'null'])('ignores damaged saved data: %s', (savedData) => {
    logIn();
    const [storageKey] = Object.keys(sessionStorage);
    sessionStorage.setItem(storageKey, savedData);

    // A new service reads the saved data again, like a page refresh.
    const refreshed = TestBed.runInInjectionContext(() => new AuthService());

    expect(refreshed.isLoggedIn()).toBe(false);
  });

  it('sends the token to our API only', () => {
    logIn();
    http.get('/api/bookmarks').subscribe();
    http.get('https://example.com/data').subscribe();

    const apiRequest = server.expectOne('/api/bookmarks').request;
    const otherRequest = server.expectOne('https://example.com/data').request;
    expect(apiRequest.headers.get('Authorization')).toBe('Bearer my-token');
    expect(otherRequest.headers.has('Authorization')).toBe(false);
  });

  it('logs out and opens the login page when the server rejects the token', async () => {
    logIn();
    http.get('/api/bookmarks').subscribe({ error: () => undefined });
    server.expectOne('/api/bookmarks').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isLoggedIn()).toBe(false);
    await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/login?expired=true'));
  });

  it('sends a visitor to the login page', async () => {
    await RouterTestingHarness.create('/');

    expect(TestBed.inject(Router).url).toBe('/login');
  });

  it('sends a logged-in user from the login page to the search page', async () => {
    logIn();
    await RouterTestingHarness.create('/login');

    // The search page opened, and it loads the bookmarks.
    server.expectOne('/api/bookmarks').flush([]);
    expect(TestBed.inject(Router).url).toBe('/');
  });

  it('explains why the login failed', async () => {
    const harness = await RouterTestingHarness.create('/login');
    const page = harness.routeNativeElement as HTMLElement;
    const [username, password] = Array.from(page.querySelectorAll('input'));
    type(username, 'demo1');
    type(password, 'wrong');

    page.querySelector('form')?.dispatchEvent(new Event('submit'));
    server.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    await harness.fixture.whenStable();

    expect(page.textContent).toContain('Wrong username or password.');
  });
});

function type(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
}
