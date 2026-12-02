# MPFT Clinic Space - Decisions, Assumptions and Trade-offs

Running log, updated as the build progresses. It feeds the README section
"Assumptions, design decisions and trade-offs".

Status key: **Agreed** (confirmed), **Proposed** (awaiting confirmation), **Open** (needs an answer).

---

## Start here

The ten decisions that matter most (click a row number to jump to it; each row has a ↑ to come back):

| Topic | Decision | Row |
|---|---|---|
| Stack | React + TypeScript front end; ASP.NET Core Web API with EF Core and SQL Server (LocalDB by default) | [D-01](#d-01), [D-03](#d-03) |
| Sign-in | Cookie authentication, BCrypt password hashes | [D-04](#d-04), [D-13](#d-13) |
| Access control | Three layers: signed in, role, ownership; every denial is audited | [D-14](#d-14) |
| Final decisions | One atomic update, so two admins cannot both decide the same request | [D-07](#d-07) |
| Audit trail | Append-only, written in the same transaction as the change; admins only | [D-15](#d-15), [section 3](#3-audit-log-for-readme) |
| Email | Saved as an HTML file (no mail server needed); optional test recipient and SMTP; a failure never undoes a decision | [D-05](#d-05), [D-21](#d-21) |
| Times | Stored as UTC, entered and shown as UK time; non-existent clock-change times are refused | [A-11](#a-11), [D-29](#d-29) |
| Security extras | Custom header against cross-site request forgery; sign-in rate limit | [D-26](#d-26), [D-27](#d-27) |
| UI | NHS Design System look, native HTML, minimal ARIA | [D-18](#d-18), [D-19](#d-19), [D-23](#d-23) |
| Tests | 128 automated tests, each checked by deliberately breaking the code | [D-06](#d-06) |

---

## 1. Decisions

| ID | Area | Decision | Why / alternatives | Trade-off | Status |
|----|------|----------|--------------------|-----------|--------|
| <a id="d-01"></a>D-01 [↑](#start-here) | Front end | React + TypeScript (Vite), Tailwind | Matches the Trust's core stack (JD). Alternative: Razor Pages, simpler but off-stack | More moving parts (two projects, CORS/proxy) than server-rendered pages | Agreed |
| <a id="d-02"></a>D-02 [↑](#start-here) | Back end | ASP.NET Core Web API, C# on **.NET 10 (LTS)** | Trust stack is .NET/C#. .NET 10 is LTS and installed locally | None significant | Agreed |
| <a id="d-03"></a>D-03 [↑](#start-here) | Database | SQL Server, **LocalDB as the default for local dev**, EF Core + migrations. Connection string is configurable. A Docker SQL Server option was considered and dropped from the README because it was never run on the development machine | Trust stack is SQL Server. LocalDB needs no server install on Windows machines with Visual Studio / SQL Server Express. Alternative considered: SQLite (easiest to run, but off-stack) | LocalDB is Windows-only and ships with Visual Studio or SQL Server Express; a reviewer without it uses the Docker option. Both paths are documented step by step | Agreed |
| <a id="d-04"></a>D-04 [↑](#start-here) | Auth | **Cookie authentication** (ASP.NET Core cookie auth): `HttpOnly`, `SameSite=Strict`, `Secure` outside local dev. Not JWT | Simple, built in, and the cookie is not readable by JavaScript. Fits a single React app with its own API, and is how a web app behind Entra would also end up. Alternatives considered: JWT bearer token (needs token creation, expiry, refresh and a React interceptor; token theft risk if kept in `localStorage`; stays valid after logout unless revoked), JWT in an `HttpOnly` cookie | Cookies need CSRF protection: mitigated with `SameSite=Strict` and serving React and the API from the same origin (Vite proxy in development). A JWT would suit mobile or third-party API clients better, but they are not needed here. README notes production would use Microsoft Entra | Agreed |
| <a id="d-05"></a>D-05 [↑](#start-here) | Email | `IEmailSender` interface with one implementation (`EmailSender`) that **always saves each email as an HTML file** in a `sent-emails` folder (so it can be shown, or printed to PDF, without a mail server) and **additionally sends over SMTP only if `Email:Smtp:*` settings are present**. `DecisionEmailService` builds the message when a request is accepted or rejected. The decision is already saved by then, so a failed email does not undo it: it is recorded as `EmailFailed` (and a success as `EmailSent`, actor `system`) in the audit log | Brief allows configurable SMTP or a local capture; this gives both, and the interface keeps it testable. Alternative: MailKit for SMTP (more capable, extra dependency); `System.Net.Mail.SmtpClient` is enough here | No retry if sending fails; plain-text body only; `SmtpClient` is a legacy API | Agreed |
| <a id="d-21"></a>D-21 [↑](#start-here) | Email | **Test recipient**: if `Email:TestRecipient` is set, every notification goes to that address instead of the requester's, and the body starts with "[TEST MODE] This email was meant for ...". The seed users have fake `example.nhs.uk` addresses, so this is how a real inbox can receive the email. The author's address is kept in user secrets, **not** in the repo, because the repo is public; the README tells reviewers to set their own address (and optionally SMTP details) | Makes the notification demonstrable end to end without exposing a personal email address on GitHub | A reviewer must set one config value to see a real email; otherwise they read the saved file | Agreed |
| <a id="d-06"></a>D-06 [↑](#start-here) | Tests | **xUnit for the API (76 tests), Vitest + Testing Library + jsdom for the web app (52 tests).** API tests are pure rule tests, service tests on an in-memory SQLite database with a fake email sender, and HTTP tests that start the real app in memory (`WebApplicationFactory<Program>`, which needs `public partial class Program;` in `Program.cs`). Web tests draw components and pages with a stand-in user and mocked API calls | Standard for the stack; no SQL Server, browser or set-up needed, so one command runs them | **SQLite is not SQL Server**, so migrations, SQL Server constraints and its case-insensitive matching are not exercised. Two admins deciding at the very same moment is not tested in parallel (the sequential double decision is). No browser, visual or real SMTP tests. **To check that tests can fail,** 186 deliberate breaks were made one at a time in throwaway copies; 185 are caught. That found and fixed weak tests (for example one that no single break could fail, and conversions that a winter date hides). The one miss, trimming spaces from the sign-in email, cannot be seen from a test because a browser removes the spaces itself | Agreed |
| <a id="d-25"></a>D-25 [↑](#start-here) | Bug found by the tests | `DecisionEmailService` now reads the request with `AsNoTracking()`. Within one database session it could read a copy loaded earlier and describe the request as *rejected* when it had just been accepted. It could not happen in the running app (every web request has its own session), but the email should never depend on that | Found by the first run of the email tests | None; a read-only query | Agreed |
| <a id="d-26"></a>D-26 [↑](#start-here) | Security | **Protection against cross-site request forgery (CSRF): any call that changes data (anything but GET, HEAD, OPTIONS) under `/api` must carry the header `X-Requested-With: XMLHttpRequest`, otherwise the API answers 403.** Small middleware in `Program.cs`; the web app sends the header from one shared constant (`csrfHeader.ts`) on all four POSTs (sign in, sign out, create request, decide) | The cookie is already `SameSite=Strict`, which stops most forged requests. A custom header is a second, independent layer: a form on another site cannot add one, and a browser will not send one cross-origin because the API does not allow it (no CORS). Alternative: ASP.NET anti-forgery tokens, which need a token fetched and sent back on every call; more moving parts for a same-site app | The header is a convention, not a secret: it protects against browsers, not against someone calling the API by script (who would need the cookie anyway). A new API caller must send it | Agreed |
| <a id="d-27"></a>D-27 [↑](#start-here) | Security | **Sign-in is rate limited: 10 attempts a minute per IP address (setting `RateLimit:LoginPerMinute`), then 429.** ASP.NET's built-in fixed-window limiter on the login endpoint only. The sign-in page shows "Too many sign-in attempts. Wait a minute and try again." | Slows password guessing; built in, no extra package. The limit counts every attempt, right or wrong | Per IP address: behind a proxy or shared office network every user looks like one address, so one person's failures can block others for a minute (a deployment would need the proxy's forwarded address). The counter is in memory, so it resets on restart and is per server. Refused attempts are not written to the audit log (they never reach the login code). There is no per-account lockout | Agreed |
| <a id="d-28"></a>D-28 [↑](#start-here) | Validation | **The sink and clinical couch answers are required by the API, not only by the form. The decision must be exactly Accepted or Rejected.** The two fields are `bool?` with `[Required]`; a missing answer gives a 400 with the same message as the form | Before, a call that left them out silently saved "No", and a decision of an undefined number (e.g. 99) reached the database constraint and gave a 500; both now give a 400. A script could skip a question the form insists on. Yes/No is still not pre-selected on the form (D-23) | None of note | Agreed |
| <a id="d-29"></a>D-29 [↑](#start-here) | Dates | **UK times that do not exist, or happen twice, are handled.** On the day the clocks go forward (e.g. 01:30 on 28 March 2027) the time is refused with "That time does not exist, because the clocks go forward then. Choose a different time." (before, it crashed with a 500). On the day they go back, a time that happens twice (01:30 on 25 October 2026) is accepted and read as the **later** one (standard time) | A clear message beats an error page; for the repeated hour one reading must be chosen | The later reading is a choice: a requester who meant the first 01:30 gets an hour later. Nobody books clinical space at 01:30 on those nights, so this was not worth asking about on the form | Agreed |
| <a id="d-07"></a>D-07 [↑](#start-here) | Workflow | **A decision is final.** Only a request in `Submitted` can be accepted or rejected; Accepted/Rejected cannot be changed or reversed (was Q-01) | Simple, auditable, no ambiguity about what the requester was told by email. Alternative: allow reversal with an audit trail | If an admin decides wrongly, it cannot be corrected in the app (would need a database change or a new request). Out of scope for this exercise | Agreed |
| <a id="d-08"></a>D-08 [↑](#start-here) | Validation | **Start time must not be in the past** (was Q-02). End must be after start. Checked on both client and server; server is authoritative | Prevents requests for space that can't be provided | Rejects retrospective requests that might be legitimate in real use; "now" is judged by the server clock in UK time | Agreed |
| <a id="d-09"></a>D-09 [↑](#start-here) | Workflow | **Optional decision reason** (was Q-03): admin may enter a reason (max 500 chars) when accepting or rejecting. Stored in `DecisionReason`, shown on the request details page and included in the email | Gives the requester an actionable outcome. Kept optional because the brief does not require it | Admins can decide without explanation, so requesters may be left unsure why | Agreed |
| <a id="d-10"></a>D-10 [↑](#start-here) | Scope | **All optional enhancements in the handout are in scope** (admin search/filter/sort, audit information, accessibility, separation of concerns). **Audit trail is a top priority**: full append-only audit log, not just timestamps | Author's call: audit is important in a clinical/NHS setting and the handout lists it as optional | More build and test effort; core workflow must still be delivered first and well | Agreed |
| <a id="d-11"></a>D-11 [↑](#start-here) | Scope | **Keep only what is needed**: no tables, columns, endpoints or screens beyond what the handout and the audit requirement call for | Proportionate scope, as the handout asks; less to build, test and explain | Some "nice to have" fields are left out (see data model decisions) | Agreed |
| <a id="d-12"></a>D-12 [↑](#start-here) | Architecture | **Standard, conventional ASP.NET Core**: controllers, DTOs, EF Core `DbContext` and migrations, services for business rules (requests, audit, email), dependency injection, data annotations for validation. Interfaces only where something must be swapped or tested (e.g. the email sender) | The job is a standard application; the team will recognise the patterns; easier to explain at interview | Less clever than minimal APIs or CQRS/MediatR, but less to learn and maintain | Agreed |
| <a id="d-13"></a>D-13 [↑](#start-here) | Security | **Passwords hashed with BCrypt** (`BCrypt.Net-Next`, work factor 12). Seed passwords from the spreadsheet are hashed on import | Widely recognised, easy to explain. Alternative: ASP.NET built-in `PasswordHasher` (PBKDF2), no extra package | One extra dependency. BCrypt only uses the first 72 bytes of a password, which is fine for this exercise | Agreed |
| <a id="d-14"></a>D-14 [↑](#start-here) | Security | **RBAC in three layers**: (1) `[Authorize]` on controllers (unauthenticated = 401); (2) `[Authorize(Roles = "Admin")]` on admin-only endpoints (wrong role = 403); (3) ownership check in the request service so a requester can only read their own requests (403 otherwise). Role and user ID come from the signed cookie claims. Denials are written to the audit log as `AccessDenied`. React hides admin links from requesters for convenience only; the API enforces everything | Basic RBAC required by the handout; server-side enforcement is the only trustworthy check | A 403 reveals that a request ID exists; acceptable here and clearer for users than a 404 | Agreed |
| <a id="d-15"></a>D-15 [↑](#start-here) | Audit | **Only admins can see audit data**: the admin audit page, `GET /api/audit`, and the audit history on a request. Requesters see only their request's status and decision reason (already on the request), not audit rows | Audit rows include which admins viewed a request, IP addresses and system entries, which requesters should not see | Requesters get no event timeline beyond status and reason | Agreed |
| <a id="d-17"></a>D-17 [↑](#start-here) | Front end | **Structure and state**: `src/pages` (one file per screen), `src/components` (reusable pieces), `src/services` (all API calls, one file per area: auth, locations, requests, audit, plus a shared fetch helper), `src/types`/colocated types. **Shared state via React Context**, used only for the signed-in user and role. Page data (requests, locations, audit) is fetched by the page that uses it. Shared data types are exported from the service that returns them; props types stay beside their component | The only truly global state is the current user, so Context is enough and adds no dependency. Keeping `fetch` calls in services keeps pages and components free of API details. Alternatives: Zustand (small store, extra dependency for one value), Redux Toolkit (most code, no benefit at this size) | Context re-renders its consumers when the user changes (irrelevant for one rarely-changing value). If shared state grows, a store such as Zustand could be added later | Agreed |
| <a id="d-18"></a>D-18 [↑](#start-here) | UI styling | **NHS Design System look, implemented with Tailwind**: NHS colour tokens (blue `#005EB8`, dark blue `#003087`, green `#007F3B`, red `#D5281B`, grey `#F0F4F5`, yellow focus), Arial, header bar with text app name (no NHS logo, as its use is restricted), labels above inputs, hint and inline error text, an error summary on forms, visible yellow focus outline, status tags (Submitted blue, Accepted green, Rejected red). Small shared components: `Layout`, `Button`, `FormField`, `ErrorSummary`, `StatusTag` | The JD lists both Tailwind and the NHS Design System. Alternative: the official `nhsuk-frontend` package (real NHS styles, but plain CSS/HTML that overlaps and conflicts with Tailwind) | We write the components ourselves, so they follow NHS patterns rather than being the official components. Not pixel-identical to the official design system | Agreed |
| <a id="d-19"></a>D-19 [↑](#start-here) | Accessibility | **Native HTML elements first, minimal ARIA.** Use `header`, `nav`, `main`, `h1`-`h3`, `button`, `a`, `table` (with `th scope`), `form`, `label` linked to its input, `fieldset`/`legend` for Yes/No radio groups. ARIA only where HTML cannot express it: `aria-label` on `nav`, `aria-describedby` for hint and error text, `aria-invalid` on invalid fields, an error summary announced to screen readers. A "Skip to main content" link, a visible yellow focus outline, one `h1` per page, and status shown as text (not by colour alone) | Handout lists accessibility as an optional enhancement and the JD asks for accessible UI. Native elements give keyboard and screen-reader support for free; ARIA on a styled `div` is easy to get wrong | Not a full WCAG audit or screen-reader test pass; kept to the basics | Agreed |
| <a id="d-20"></a>D-20 [↑](#start-here) | Back end | **OpenAPI (auto-generated API spec) removed from the template**: `Microsoft.AspNetCore.OpenApi` package, `AddOpenApi()` and `MapOpenApi()`. Template samples (`WeatherForecast`, `.http` file, `UnitTest1`) deleted | The package pulled in `Microsoft.OpenApi 2.0.0`, which has a known high-severity vulnerability (GHSA-v5pm-xwqc-g5wc, build warning NU1903), and the app does not use the generated spec. Alternative: pin a patched version | No generated API documentation or spec page. Can be re-added later with a patched package if wanted | Agreed |
| <a id="d-22"></a>D-22 [↑](#start-here) | Front end | **Admin request list has search (reference, requester, building, site, region), a status filter and a sort dropdown**, all done in the browser on the already-loaded list | Optional enhancement in the handout (D-10). No backend change needed. A sort dropdown is simpler than clickable column headers and works well with keyboard and screen readers | Would not scale to thousands of requests; the server would then need to filter, sort and page. Filters reset when leaving the page | Agreed |
| <a id="d-23"></a>D-23 [↑](#start-here) | UI styling | **UI checked against the NHS Design System (service-manual.nhs.uk, read 1 Dec 2026) and aligned:** colours, 19px body text, link and focus states (yellow fill and dark bar for links and buttons; dark border inside a yellow ring for inputs, copied from the live NHS Jobs sign-in page), error summary above the `h1` with focus and an "Error: " tab title, Yes/No not pre-selected, sharp-cornered 40px form controls, one shared table style in `index.css`. **Header follows the NHS Jobs layout:** service name left, user name (with "(Administrator)" for admins only) and Sign out right, then tabs, with the current tab marked by a white bar and `aria-current="page"`. **Every page is 1200px wide** (one constant in `Layout.tsx`, not the NHS 960px) because the six-column audit table does not fit in 960px and different widths made the header jump between pages | The handout asks for accessible UI and the JD names the NHS Design System; checking the source avoided relying on memory | **Not done:** green confirmation panel, NHS date input (the browser's date-time field is used), summary-list request details, a confirmation step before rejecting, and the NHS logo (restricted). Create request is not protected against a double click on the server (decisions are). Some NHS pages were only partly read, and the focus-state page itself was not read | Agreed |
| <a id="d-24"></a>D-24 [↑](#start-here) | UI | **The new request form stays on one page** (sections: your details, budget, location, when, requirements, terms), not a multi-step "one question per page" form with Back, Continue and a Check your answers page | The form has about 10 questions, which fits one scrolling page; the handout asks for a proportionate scope and the core workflow done well. A stepped form would need form state kept across steps, per-step validation, a Check your answers page and more tests, with little time left | Less like the longer NHS and GOV.UK journeys, and no review screen before submitting. A three-step version (budget / location and when / requirements and terms, then Check your answers) was considered and could be added later as a separate change | Agreed |
| <a id="d-16"></a>D-16 [↑](#start-here) | Way of working | **The author creates the projects** (backend solution and React app). Code is then added piece by piece, each piece discussed first, so the author knows where everything is and can explain it at interview | Understanding and ownership of the solution is required by the handout (AI use section) | Slower than generating everything at once, but safer and easier to defend | Agreed |

## 2. Data model

### Tables

**Users**
`Id`, `FullName`, `Email` (unique), `PasswordHash`, `Role` (`Requester` | `Admin`)

**Regions**
`Id`, `Name` (unique). 11 rows.

**Sites**
`Id`, `RegionId` (FK), `Name`. Unique on (`RegionId`, `Name`). 22 rows.

**Buildings**
`Id`, `SiteId` (FK), `Name`. Unique on (`SiteId`, `Name`). 44 rows.

**Requests**
`Id`, `RequesterId` (FK -> Users), `BuildingId` (FK -> Buildings), `CostCode`, `BudgetHolderName`, `BudgetHolderEmail`, `StartUtc`, `EndUtc`, `SinkRequired`, `ClinicalCouchRequired`, `AdditionalRequirements` (nullable), `Status` (`Submitted` | `Accepted` | `Rejected`), `DecisionReason` (nullable), `CreatedUtc`, `UpdatedUtc`

**AuditLogs** (append-only)
`Id`, `TimestampUtc`, `ActorUserId` (nullable FK -> Users), `ActorEmail`, `Action`, `EntityType`, `EntityId`, `Details`, `IpAddress`

### Relationships

How the six tables connect. `PK` is the primary key, `FK` a foreign key, `UK` a unique value. Read each line as "one X has many Y".

```mermaid
erDiagram
    REGIONS  ||--o{ SITES      : "has many"
    SITES    ||--o{ BUILDINGS  : "has many"
    BUILDINGS ||--o{ REQUESTS  : "is requested in"
    USERS    ||--o{ REQUESTS   : "raises (requesters)"
    USERS    |o--o{ AUDITLOGS  : "performs"

    USERS {
        int Id PK
        string FullName
        string Email UK
        string PasswordHash
        string Role "Requester or Admin"
    }
    REGIONS {
        int Id PK
        string Name UK
    }
    SITES {
        int Id PK
        int RegionId FK
        string Name
    }
    BUILDINGS {
        int Id PK
        int SiteId FK
        string Name
    }
    REQUESTS {
        int Id PK
        int RequesterId FK
        int BuildingId FK
        string CostCode
        datetime StartUtc
        datetime EndUtc
        string Status "Submitted, Accepted or Rejected"
    }
    AUDITLOGS {
        long Id PK
        int ActorUserId FK "optional"
        string Action
        string EntityType "soft link, no FK"
        int EntityId "soft link, no FK"
    }
```

| Table | Relates to | Type | Plain words | If the parent is deleted |
|---|---|---|---|---|
| Regions | Sites | One to many | One region has many sites; a site belongs to one region | Its sites are deleted too (EF default for a required link) |
| Sites | Buildings | One to many | One site has many buildings; a building belongs to one site | Its buildings are deleted too (EF default) |
| Buildings | Requests | One to many | One building can have many requests; a request is for one building | Blocked while requests exist (Restrict) |
| Users (requesters) | Requests | One to many | One requester can raise many requests; a request has one requester | Blocked while requests exist (Restrict) |
| Users (any role) | AuditLogs | One to many, optional | One user can have many audit rows; a row has at most one user (none for a failed sign-in with an unknown email) | Blocked while audit rows exist (Restrict) |
| Requests | AuditLogs | One to many, **no foreign key** | One request has many audit rows (created, viewed, decided, email sent). The row names it with `EntityType` + `EntityId` | Not enforced, so the log can never be changed by editing requests |

**Things worth knowing**

- **No one-to-one and no many-to-many tables.** A request is for one building and one time window (A-03), and a user has a single role held as a column on `Users` (M-03), so no link tables are needed.
- **Admins are in `Users`** (Role = `Admin`). They never raise requests, so they have no link to `Requests`. Their link is through `AuditLogs`: each decision and each view of a request is a row with the admin as actor. `Requests` has no "decided by" column, so who decided is read from the audit trail (a trade-off: simpler table, but "who decided" is not a plain join).
- **Site and Region of a request are not stored on it.** They are reached through the building: Request, then Building, then Site, then Region (M-02).
- **Why the audit log has no foreign key to Requests:** it is append-only history, and a hard link would let a change to requests reach into the log.

### Data model decisions

| ID | Decision | Why / alternatives | Trade-off | Status |
|----|----------|--------------------|-----------|--------|
| <a id="m-01"></a>M-01 [↑](#start-here) | Region/Site/Building as three normalised tables | Mirrors the spreadsheet hierarchy and drives dependent dropdowns | Extra joins vs one flat table | Agreed |
| <a id="m-02"></a>M-02 [↑](#start-here) | A request stores only `BuildingId`; Site and Region come from joins | Single source of truth, no inconsistent combinations possible | Slightly more complex queries | Agreed |
| <a id="m-03"></a>M-03 [↑](#start-here) | Role as a single column on Users (enum stored as string) | Brief: "appropriate role or administrator indicator". Two roles only | Cannot assign multiple roles; a Roles table would be over-engineering | Agreed |
| <a id="m-04"></a>M-04 [↑](#start-here) | Status as an enum stored as string with a check constraint (no lookup table) | Fixed set of 3; readable in the DB | Adding statuses needs a migration | Agreed |
| <a id="m-05"></a>M-05 [↑](#start-here) | Requester name/email are not copied onto the request; read from Users via FK | Avoids duplicated data | If a user's email later changes, old requests show the new one; notifications go to the current email | Agreed |
| <a id="m-06"></a>M-06 [↑](#start-here) | Times stored as UTC; entered and displayed as UK local time (Europe/London) | Avoids daylight-saving bugs | Conversion logic at the API boundary | Agreed |
| <a id="m-07"></a>M-07 [↑](#start-here) | Budget holder is just three typed fields on the request (cost code, name, email); no budget holder table or account | The supplied data has no budget holders; they never sign in | No validation that the budget holder exists | Agreed |
| <a id="m-08"></a>M-08 [↑](#start-here) | **Request reference is derived from the Id**, formatted `MPFT-CS-{Id}` with no padding (e.g. `MPFT-CS-7`). Not stored | One source of truth; cannot drift or duplicate. URLs and API use the plain number | Changing the format later is a code change | Agreed |
| <a id="m-09"></a>M-09 [↑](#start-here) | **Decision is one atomic update** that only succeeds while `Status = Submitted`; no `RowVersion` column | Stops two admins deciding the same request, with less complexity | Concurrency is handled in the update statement rather than by an optimistic-concurrency token | Agreed |
| <a id="m-21"></a>M-21 [↑](#start-here) | **Identity cache turned off** by migration `IdentityCacheOff` (`IDENTITY_CACHE = OFF`). Request numbers (`MPFT-CS-{Id}`, M-08) are the auto-number `Id`; SQL Server reserves a block of numbers in memory and loses the unused ones if it stops unexpectedly, which showed as jumps in test data (2 then 1002). The statement is wrapped in `TRY/CATCH`, so a login without permission does not stop the app starting | Keeps references tidy for screenshots and users. Alternative: a separate stored reference column (more code, and would not close gaps) | **Not proven end to end:** a restart test did not reproduce a jump, so the effect on jumps is unverified (the setting change and the swallowed error were verified). Existing numbers are not renumbered, and a rolled-back insert still uses a number, so gaps cannot be ruled out | Agreed |
| <a id="m-10"></a>M-10 [↑](#start-here) | Passwords are stored only as BCrypt hashes (work factor 12). The two sample passwords supplied with the exercise appear as constants in `DbSeeder.cs` so they can be hashed at seed time, and are listed in the README so reviewers can sign in. They are public test data, not real credentials | Brief requires secure password storage. Alternative: commit pre-computed hashes (but the README must list the passwords anyway) | Sample passwords are visible in the source code; acceptable for exercise data only, never for real credentials | Agreed |
| <a id="m-19"></a>M-19 [↑](#start-here) | **Database setup is automatic in Development**: on startup the app applies migrations and loads the starting data (22 sites, 44 buildings, 11 regions, 14 users from the spreadsheet), only into empty tables, so it is safe to run repeatedly. Seed data is written in code (`Data/DbSeeder.cs`), not read from the spreadsheet or a SQL script | A reviewer only needs to run the app; nothing to keep in step with the code. Alternative: a separate SQL script | Auto-migrating on startup is not suitable for production (a real deployment would run migrations in the release pipeline); restricted to Development for that reason | Agreed |
| <a id="m-20"></a>M-20 [↑](#start-here) | **Local connection string override**: the repo holds the default `(localdb)\MSSQLLocalDB` string for reviewers. The author's machine overrides it with .NET user secrets (instance `MpftClinic`) because the default instance on that machine has a logon trigger that rejects logins | Keeps a machine-specific setting out of the repo | None for reviewers; the author's override is not visible in the repo | Agreed |
| <a id="m-11"></a>M-11 [↑](#start-here) | Dedicated append-only `AuditLogs` table. Written in the same transaction as the change it records | Full history of who did what and when | Extra writes per action. Append-only is enforced in code (no update/delete paths) and by granting the app's DB user insert/read only on this table; a database administrator could still alter it. Tamper-proofing (hash chaining) is out of scope | Agreed |
| <a id="m-12"></a>M-12 [↑](#start-here) | **Emails are recorded as audit rows** (`EmailSent` / `EmailFailed`), not in a separate table. The dev sender also writes the email to a file | Avoids a second table | No retry state or email-specific queries | Agreed |
| <a id="m-13"></a>M-13 [↑](#start-here) | **Admin views of a request are logged** (`RequestViewed`). Requesters viewing their own requests are not logged | Access auditing of sensitive records is common in healthcare | Adds many rows; requester views not covered | Agreed |
| <a id="m-14"></a>M-14 [↑](#start-here) | **Who decided and when come from the audit log**, not from columns on the request. The request keeps `Status`, `DecisionReason` and `UpdatedUtc` | Avoids duplicating data the audit log already holds | Showing "decided by" needs a lookup in the audit log | Agreed |
| <a id="m-15"></a>M-15 [↑](#start-here) | **Terms acceptance is recorded in the audit log** (`RequestCreated`), not as a request column. The form still requires the checkbox, and the server rejects submissions without it | Same reasoning as M-14 | Not visible on the request row itself | Agreed |
| <a id="m-16"></a>M-16 [↑](#start-here) | **Emails sent by the system use actor `system`**: `ActorUserId` empty and `ActorEmail = "system"`. A failed login also has an empty `ActorUserId`, but `ActorEmail` holds the email that was typed. No separate `ActorType` column | Keeps the table minimal | An empty `ActorUserId` is ambiguous on its own; the two cases are told apart by `ActorEmail` | Agreed |
| <a id="m-17"></a>M-17 [↑](#start-here) | Audit never stores passwords or secrets. Failed logins record the attempted email only | Security | A mistyped password in the email field would be logged; low risk, noted | Agreed |
| <a id="m-18"></a>M-18 [↑](#start-here) | Left out deliberately: `Users.CreatedUtc`, `CreatedBy`/`UpdatedBy`, `RowVersion`, `Logout` audit action, `CorrelationId`, separate `OldValue`/`NewValue` columns (now inside `Details`) | Not needed (D-11) | Less detail than a production audit schema | Agreed |

## 3. Audit log (for README)

- **What it is:** an append-only record of significant actions in the system. Rows are only ever added, never edited or deleted.
- **What is recorded:** time, actor, action, the record it concerns, extra details (such as old and new status, decision reason, email recipient and subject, or an error), and the IP address.
- **Actions:** `LoginSucceeded`, `LoginFailed`, `RequestCreated`, `RequestViewed` (admins only), `RequestAccepted`, `RequestRejected`, `AccessDenied`, `EmailSent`, `EmailFailed`.
- **Actors:** a signed-in user; an unknown user for failed logins (email typed, no user ID); or `system` for automatic actions such as sending email.
- **Integrity:** each audit row is written in the same database transaction as the change it records. The application has no update or delete path for the table, and the README documents granting the application's database user insert and read rights only.
- **Where it is shown:** a history on each request and an audit page with filters. Both are visible to admins only (D-15).
- **Known limits:** a database administrator could still modify rows. Tamper-proofing (for example hash chaining) and retention rules are out of scope.
- **Not recorded:** passwords or other secrets.
- **Audit page and `GET /api/audit` (admins only):** filters by action, user email (contains), request number and UK date range. It returns the newest 200 matching entries together with the **total number of matches**, shown on the page as "Showing 26 of 76 records" (the request lists use the same wording, "Showing 4 of 4 requests"). There is no paging or export (trade-off: older entries are reached by narrowing the filters; paging would be needed in real use).
- **Access denials are recorded once each:** role denials are recorded centrally by the cookie "access denied" handler (method and path); a requester opening another user's request is recorded by the request service, with the request number. Calls with no sign-in at all (401) are not audited, and neither is signing out or reading the audit log itself.

## 4. Assumptions

| ID | Assumption |
|----|------------|
| <a id="a-01"></a>A-01 [↑](#start-here) | Users are pre-provisioned from the supplied spreadsheet; no self-registration, password reset or user management. |
| <a id="a-02"></a>A-02 [↑](#start-here) | Email address is the sign-in username. |
| <a id="a-03"></a>A-03 [↑](#start-here) | A request is for one building for one continuous time window. |
| <a id="a-04"></a>A-04 [↑](#start-here) | Cost code format is not specified, so validation is limited to required and a sensible max length. |
| <a id="a-05"></a>A-05 [↑](#start-here) | No clash/double-booking detection between requests (not in the brief). |
| <a id="a-06"></a>A-06 [↑](#start-here) | Requesters cannot edit or cancel a request after submission (not in the brief). |
| <a id="a-07"></a>A-07 [↑](#start-here) | Admins are any users with the Admin role; any admin can decide any request. |
| <a id="a-08"></a>A-08 [↑](#start-here) | A request is for clinical space within a building; there is no individual room entity (the supplied data stops at building level). |
| <a id="a-09"></a>A-09 [↑](#start-here) | The budget holder is only a name and email recorded on the request. They have no account and are not notified or asked to approve. Only the requester receives email. |
| <a id="a-10"></a>A-10 [↑](#start-here) | Accepting a request does not reserve the space or check availability; it is an approval record only. |
| <a id="a-11"></a>A-11 [↑](#start-here) | Times are entered and shown in UK local time (Europe/London). The screens and emails do not say "UK time", on the assumption that users are in the UK; a user in another time zone would see UK times without a label saying so. |

## 5. Open questions

| ID | Question | Outcome | Status |
|----|----------|---------|--------|
| <a id="q-01"></a>Q-01 [↑](#start-here) | Can an admin change a decision once made? | No. See D-07 | Resolved |
| <a id="q-02"></a>Q-02 [↑](#start-here) | Can a requester choose a start time in the past? | No. See D-08 | Resolved |
| <a id="q-03"></a>Q-03 [↑](#start-here) | Should an admin give a reason when deciding? | Yes, optional, included in the email. See D-09 | Resolved |
| <a id="q-04"></a>Q-04 [↑](#start-here) | Database: SQL Server LocalDB or SQLite? | LocalDB only; a Docker option was dropped because it was never tested. See D-03 | Resolved |
| <a id="q-05"></a>Q-05 [↑](#start-here) | Does the handout intend requests for a specific room, or space within a building? | Treated as space within a building (no room table). Could be confirmed with Connor Bell | Open (assumption A-08 holds meanwhile) |

## 6. AI-assisted development (for README)

- Claude Code (Anthropic) is used to scaffold, draft and review code and documentation.
- All generated code is reviewed, run and tested before being kept; decisions in this log were discussed and confirmed by the author.
