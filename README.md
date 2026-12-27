# GitHub Search

Search GitHub repositories, and keep the ones you like as bookmarks.

- **Client:** Angular 22, Angular Material
- **Server:** .NET 10 Minimal API, JWT, custom in-memory session

## Run the project

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and
[Node.js](https://nodejs.org) 24.15 or later (22.22.3 or later in version 22 also works).

**1. Start the server** (http://localhost:5286):

```bash
cd server
dotnet run --launch-profile http
```

**2. Start the client** in a second terminal:

```bash
cd client
npm install
npm start
```

**3. Open http://localhost:4200** and log in with one of the demo users:

| Username | Password      |
| -------- | ------------- |
| `demo1`  | `Demo1-Pass!` |
| `demo2`  | `Demo2-Pass!` |

With two users you can see that each one has separate bookmarks.

> Login is limited to 5 attempts per minute, including successful ones.

## Run the tests

```bash
cd server.tests
dotnet test
```

```bash
cd client
npm test -- --watch=false
```

The tests do not need internet access or a running server.

## How it works

```text
Browser (Angular) ──/api + JWT──> .NET API ──keyword only──> GitHub
                                     │
                                     └── session: the bookmarks of each user
```

1. The user logs in, and the server returns a signed JWT that is valid for one hour.
2. The client attaches the token to every request to our API.
3. The server checks the token, searches GitHub and returns the results.
4. A bookmark sends the entire repository object, and the server keeps it in the user's session.
   The session is found by the username inside the signed token.

### API

| Method | Address                          | Description                       |
| ------ | -------------------------------- | --------------------------------- |
| POST   | `/api/auth/login`                | Returns a token                   |
| GET    | `/api/repositories/search?q=...` | Searches GitHub                   |
| GET    | `/api/bookmarks`                 | Returns the bookmarks of the user |
| POST   | `/api/bookmarks`                 | Saves a repository                |
| DELETE | `/api/bookmarks/{repositoryId}`  | Removes a bookmark                |

All of them except login require a token. `server/GithubSearch.Api.http` has ready requests for
Visual Studio and VS Code.

### Project structure

```text
server/
  Program.cs        Settings and startup
  Endpoints/        Receive requests and return responses
  Services/         GitHub search, tokens, demo users, session
  Configuration/    Authentication and the login limit
server.tests/       API tests, with a fake GitHub and a fake clock
client/src/app/
  auth/             Login page, token, interceptor, route guards
  search/           Search page
  bookmarks/        Bookmarks page and service
  repositories/     Repository card and gallery, shared by both pages
```

## Design decisions

- **Session in the server's memory, no database.** The assignment asks to keep bookmarks in the
  user's session, so for a project of this size memory is enough. Bookmarks survive logging out and
  in again, but not a server restart. The store is behind an interface (`ISessionStore`), so it can
  be replaced with Redis or a database without changing the endpoints.
- **Limits on the session.** Up to 100 bookmarks per user, and a session is removed after 24 hours
  without use, so memory does not grow without control.
- **Demo users, no registration.** Registration was not requested. A real system would keep users in
  a database with hashed passwords.
- **Random signing key at startup.** No secret is stored in the repository, and there is nothing to
  configure. The trade-off is that restarting the server logs everyone out. A real system would load
  the key from a secret vault.
- **Token in `sessionStorage`.** Simple, and it shows clearly how the JWT is sent. A script running in
  the page could read it, so for a production system I would consider an `HttpOnly` cookie together
  with CSRF protection.
- **Development proxy instead of CORS.** The browser sees a single address, so the API stays closed
  to other sites.

I added one thing that was not requested: the name of each repository links to its page on GitHub.

## Limitations and possible improvements

- Only the first 30 results are shown. Paging can be added.
- GitHub allows 10 searches per minute without authentication. A GitHub token would raise this limit.
- The project runs over HTTP on a local computer. A real deployment must use HTTPS.
- After removing a bookmark with the keyboard, the focus returns to the top of the page.

## Use of AI

I built the project together with an AI assistant (Claude). The prompts are in
[PROMPTS.md](PROMPTS.md).
