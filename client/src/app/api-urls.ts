/** Every address of our API starts with this. */
export const API_BASE_URL = '/api/';

/** All the API addresses in one place, so a change on the server is made here only. */
export const API_URLS = {
  login: `${API_BASE_URL}auth/login`,
  search: `${API_BASE_URL}repositories/search`,
  bookmarks: `${API_BASE_URL}bookmarks`,
} as const;
