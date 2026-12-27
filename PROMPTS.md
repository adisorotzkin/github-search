<div dir="rtl">

# העבודה עם AI

בניתי את הפרויקט בעזרת Claude. המסמך מציג את הפרומפטים המרכזיים, את השאלות ששאלתי על התשובות, ואת ההחלטות שהתקבלו בעקבותיהן.

## שיטת העבודה

1. **קודם להבין.** לא התחלתי בקוד לפני שהדרישות וההיגיון של כל שלב היו ברורים לי.
2. **שלב אחד בכל פעם.** לכל פרומפט יש מטרה, דרישות, גבולות ברורים ודרך לבדוק את התוצאה.
3. **לא לקבל תשובה כמובנת מאליה.** שאלתי למה, השוויתי בין חלופות וביקשתי שינויים.
4. **בדיקה לפני כל commit.** הרצתי כל שלב במחשב שלי, ביקשתי סקירה נוספת של הקוד, ושמרתי רק חלק שלם שעובד.

*הפרומפטים המובנים נוסחו יחד עם ה-AI מתוך ההחלטות שקיבלנו, ונשארו באנגלית כפי שהיו. השאלות שלי נערכו כאן לצורך בהירות.*

## ארבע החלטות מרכזיות

### למי שייכים המועדפים: להתחברות או למשתמש?

ההצעה הראשונה של ה-AI הייתה לפתוח Session חדש בכל התחברות. הטוקן תקף לשעה, ולכן המשתמש היה מאבד את המועדפים שלו שוב ושוב. לא קיבלתי את ההצעה, והתכנון השתנה עוד לפני שנכתב קוד. ה-Session מזוהה לפי המשתמש שבטוקן החתום: המועדפים נשארים אחרי התחברות מחדש, ומשתמש אחד עדיין לא יכול לגשת למועדפים של אחר.

### זיכרון השרת או מסד נתונים?

לא הייתי בטוחה שנכון לשמור הכול בזיכרון, ולכן עצרתי לבדוק. הדרישה היא לשמור ב-Session, שהוא אחסון זמני מטבעו, ולפרויקט בגודל הזה זיכרון השרת מתאים. כדי שזו תהיה בחירה אחראית נקבעו גבולות: עד 100 מועדפים למשתמש, ומחיקה אחרי 24 שעות בלי שימוש. האחסון נמצא מאחורי Interface, כך שאפשר לעבור ל-Redis או למסד נתונים בלי לשנות את שאר הקוד.

### איך מגינים על ההתחברות?

- **מפתח החתימה** נוצר בכל הפעלה, ולכן אין סוד שנשמר ב-GitHub.
- **ניסיונות ההתחברות** מוגבלים, והודעת השגיאה לא מגלה אם שם המשתמש קיים.
- **שמירת הטוקן בדפדפן:** השוויתי בין `sessionStorage` ל-`HttpOnly cookie`. בחרנו ב-`sessionStorage` כי הוא פשוט ומציג בבירור את השימוש ב-JWT, ותיעדנו שבמערכת אמיתית יש לשקול cookie.

### איך יודעים שהקוד באמת עובד?

לפני ששמרתי שלב, ביקשתי סקירה נוספת גם כשהכול נראה תקין. הסקירות מצאו תקלות שלא רואים בשימוש רגיל: GitHub שלא עונה בזמן, תשובה שאינה JSON, ותוצאות ישנות שנשארו על המסך אחרי "אחורה". לכן נוספו גם בדיקות אוטומטיות, 26 לשרת ו-20 ללקוח. את בדיקות השרת בחנו גם הפוך: ה-AI שבר את הקוד בכוונה בעשרה מקומות, והן נכשלו בכל אחד מהם.

היו גם דברים שה-AI לא יכול היה לבדוק: בסביבה שלו לא הייתה גישה ל-GitHub ולחבילת ה-JWT של Microsoft, והוא עבד עם תחליפים. לכן ההרצה אצלי, מול GitHub והחבילות האמיתיות, הייתה חלק הכרחי מכל שלב.

## 1. הבנת הדרישות

**שאלתי:**

- לפני שמתחילים, מה בדיוק נדרש? ביקשתי הסבר לעומק, עם המחשה של התוצאה.
- האם נדרש לפתוח מאגר מתוך תוצאות החיפוש?

**החלטות:** עמוד פרטים לא נדרש, ולכן הוספתי רק קישור ל-GitHub.

## 2. חיפוש ב-GitHub מצד השרת

</div>

```text
Context: .NET 10 Minimal API in /server, Angular 22 client in /client.
The initial setup is done.

Goal: Add GET /api/repositories/search?q={keyword} that searches
GitHub repositories from the server side.

Requirements:
- Put the GitHub call in a separate service behind an interface.
- Use a typed HttpClient and escape the keyword.
- Return the full repository objects; bookmarks will need them later.
- Return clear errors for an empty keyword, the GitHub rate limit,
  and GitHub being unavailable.
- Keep the code clean, with short comments explaining why.

Out of scope: JWT, session and bookmarks.

Verify: Give me commands to test a valid search and an empty keyword,
and explain the main design decisions so I can review them.
```

<div dir="rtl">

**שאלתי:** איפה נשמרת הכתובת של GitHub? האם נכון להעביר אותה להגדרות, והאם יש עוד מה לשפר לפני שממשיכים?

מכאן נולד פרומפט נוסף:

</div>

```text
Review the GitHub search code before we continue to JWT.

Improve it without adding unnecessary complexity:
- Move the GitHub base URL to appsettings.json and fail at startup
  if it is missing.
- Set a 10-second timeout and return 504 when GitHub is too slow.
- Limit the keyword length and return 400 when GitHub rejects the query,
  instead of reporting that GitHub is unavailable.
- Move the endpoint out of Program.cs into its own file.

Verify: Test each error case and explain every change.
```

<div dir="rtl">

**החלטות:** השוויתי גם בין Controllers ל-Minimal API, ובחרתי ב-Minimal API כי הפרויקט קטן והוא דורש פחות קוד.

## 3. התחברות עם JWT

**שאלתי לפני הקוד:** מה ההיגיון של התהליך? האם צריך הרשמה, או רק התחברות?

</div>

```text
Context: The GitHub search endpoint works and is committed.

Goal: Add JWT authentication between the Angular client and the API.

Requirements:
- Add POST /api/auth/login that validates one of two demo users and
  returns a JWT. No registration, because it was not requested.
- Include the username and a unique session ID in the token. The custom
  session in the next step will use this ID.
- Validate the signature, issuer, audience and expiration (1 hour).
- Require a valid token for the search endpoint.
- Never commit a signing key. Generate a random one at startup and
  explain the trade-off.
- Limit login attempts, and return the same error for a wrong username
  and a wrong password.
- Keep token creation in its own service, with short comments.

Out of scope: refresh tokens, session storage, bookmarks.

Verify: Give me commands to test a successful login, a wrong password,
and a search with and without a token. Explain each file before I commit.
```

<div dir="rtl">

**שאלתי לפני ה-commit:**

- התהליך העסקי ברור לי, אבל לא המימוש. מה עושה כל קובץ, ולמה יש כל כך הרבה?
- האם הכול נעשה בדרכים מקובלות, והאם יש מה לתקן?

**החלטות:** בהרצה הראשונה אצלי קובץ הגדרות לא היה מעודכן, וזה נראה כמו סיסמה שגויה. עכשיו השרת לא עולה בלי משתמשי ההדגמה, ומסביר מה חסר. מזהה ה-Session שמופיע בפרומפט הוסר מהטוקן בשלב הבא.

## 4. Session מותאם ומועדפים

**שאלתי על ההצעה הראשונה:**

- האם באמת נכון לשמור הכול בזיכרון השרת?
- לא הגיוני שהמשתמש לא יראה את המועדפים שלו אחרי שהתחבר מחדש.

זה הפרומפט אחרי השינוי:

</div>

```text
Context: GitHub search and JWT authentication work and are committed.

Goal: Store bookmarks in a custom server-side session.

Requirements:
- Implement the session ourselves. Do not use ASP.NET Core's AddSession.
- Find the session only by the username in the validated token, so users
  cannot access each other's bookmarks.
- Keep bookmarks when the user logs out and logs in again.
- Remove a session after 24 hours without use and free its memory.
- Remove the unused session ID (sid) from the token.
- Add endpoints to add, list and remove bookmarks. All require a token.
- Store the entire repository object returned by GitHub.
- Ignore duplicates and limit each session to 100 bookmarks.
- Make it safe for simultaneous requests.

Out of scope: database, and keeping bookmarks after a server restart.

Verify: Test that two users see only their own bookmarks. Explain the
files one at a time before I commit.
```

<div dir="rtl">

**לפני ה-commit** ביקשתי סקירה מלאה. בעקבותיה תוקן מצב שבו תשובה מ-GitHub שאינה JSON החזירה שגיאה כללית.

## 5. עמוד ההתחברות

**שאלתי לפני הקוד:**

- למה לשמור את הטוקן ב-`sessionStorage` ולא ב-`HttpOnly cookie`?
- האם Proxy הוא הדרך המקובלת לחבר בין שני פורטים, או שעדיף לאשר את הכתובת בשרת (`AllowOrigin`)?

</div>

```text
Context: The API is complete and committed. The Angular 22 client is
still the default template, with Angular Material installed.

Goal: Add login to the client.

Requirements:
- Replace the template with a login page using Angular Material and a
  reactive form with validation.
- Keep the token in an AuthService, using sessionStorage.
- Add an interceptor that attaches the token to our API requests only,
  and returns the user to the login page on a 401.
- Add a route guard for pages that require login, and a logout button.
- Use a development proxy instead of opening CORS on the API.
- Show clear messages for wrong details, too many attempts, and a
  server that is not running.
- Use standalone components and signals. Keep the page accessible.

Out of scope: the search page and bookmarks. Add an empty placeholder.

Verify: Build, run the tests, and explain the files one at a time.
```

<div dir="rtl">

**ביקשתי שינויים:**

- כתובת ה-API צריכה להיות קבוע, ולא טקסט בתוך הקוד.
- העיצוב הראשון לא היה טוב בעיניי. ביקשתי אחר, ובחרתי אחד מתוך שלושה כיוונים.

**לפני ה-commit** ביקשתי סקירה נוספת. היא מצאה שמידע פגום בדפדפן גורם לעמוד ריק. התקלה תוקנה, ונוספה לה בדיקה.

## 6. עמוד החיפוש

</div>

```text
Context: Login works and is committed. The search page is a placeholder.

Goal: Build the search page with a gallery of results.

Requirements:
- Search with a button or the Enter key.
- Show each repository as a card with its name, the owner's avatar and a
  bookmark button. The name links to GitHub in a new tab.
- The bookmark button saves or removes the entire repository object
  through the API, and shows which repositories are already saved.
- Make the card reusable, because the bookmarks screen will use it too.
- Handle loading, no results, an empty keyword and server errors.
- Ignore the answer of an old search if a newer one was sent.
- Match the existing design. Support phones and keyboard use.

Out of scope: the bookmarks screen, paging and sorting.

Verify: Add tests, check it in a browser, and explain each file.
```

<div dir="rtl">

**לפני ה-commit** ביקשתי סקירה נוספת של כל הקוד. היא מצאה תקלה: אחרי חזרה לעמוד הריק, התוצאות הישנות נשארו על המסך. התקלה תוקנה, ונוספה לה בדיקה.

## 7. עמוד המועדפים (בונוס)

</div>

```text
Context: The search page works. Bookmarks are saved through the API.

Goal: Add a screen that shows all the bookmarked repositories (bonus).

Requirements:
- Add a /bookmarks page that requires login, and links to both pages
  in the top bar.
- Reuse the repository card. Move the shared gallery into its own
  component instead of copying it.
- Removing a bookmark removes its card.
- Handle loading, an empty list and server errors.
- Match the existing design, including phones.

Verify: Add tests, check it in a browser, and explain each file.
```

<div dir="rtl">

**שאלתי לפני ה-commit:** האם יש עוד ערכים שצריכים להיות קבועים? ה-AI אמר קודם שאין מה לתקן, והשאלה מצאה כמה כאלה.

## 8. בדיקות אוטומטיות לשרת

</div>

```text
Context: The API and the client are complete and committed. The client
has tests, and the API has none.

Goal: Add automated tests for the important behavior of the API.

Requirements:
- Create a separate xUnit project next to the server.
- Test through real HTTP requests with WebApplicationFactory.
- Replace GitHub with a fake, so tests are fast and work offline.
- Cover login, the login limit, protected endpoints, bookmarks,
  separation between users, and session expiration.
- Control the clock instead of waiting in tests.
- Give each test a name that explains the expected behavior.

Out of scope: testing .NET itself, or aiming for a coverage number.

Verify: Run all tests, and check that they fail when the behavior breaks.
```

<div dir="rtl">

**התוצאה:** 26 בדיקות, שמכסות את ההתחברות, ההרשאות, החיפוש, ההפרדה בין משתמשים ותפוגת ה-Session. הן רצות בפקודה אחת, בלי אינטרנט.

</div>
