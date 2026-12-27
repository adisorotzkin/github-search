import { Routes } from '@angular/router';
import { loggedInGuard, loggedOutGuard } from './auth/auth-guards';

// Each page is downloaded only when it is opened, so the site starts faster.
export const routes: Routes = [
  {
    path: '',
    title: 'Search | GitHub Search',
    canActivate: [loggedInGuard],
    loadComponent: () => import('./search/search-page').then((file) => file.SearchPage),
  },
  {
    path: 'bookmarks',
    title: 'My bookmarks | GitHub Search',
    canActivate: [loggedInGuard],
    loadComponent: () => import('./bookmarks/bookmarks-page').then((file) => file.BookmarksPage),
  },
  {
    path: 'login',
    title: 'Log in | GitHub Search',
    canActivate: [loggedOutGuard],
    loadComponent: () => import('./auth/login-page').then((file) => file.LoginPage),
  },

  // Any unknown address leads to the main page.
  { path: '**', redirectTo: '' },
];
