/**
 * A GitHub repository, exactly as GitHub returned it.
 * Only the fields shown on the screen are listed here. The object itself holds all the others
 * too, and they are saved together with a bookmark.
 */
export interface Repository {
  id: number;
  name: string;
  html_url: string;
  owner: {
    login: string;
    avatar_url: string;
  };
}
