/** The addresses of our pages. The pages themselves are defined in app.routes.ts. */
export const PAGE_URLS = {
  search: '/',
  login: '/login',
  bookmarks: '/bookmarks',
} as const;

/** Added to the login address when the user has to log in again, so the page can explain why. */
export const EXPIRED_PARAM = 'expired';
