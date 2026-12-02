# MPFT Clinic Space

A small internal web application for the MPFT Band 6 Applications Developer practical exercise.

- **Requesters** sign in, raise a request for clinical space, and follow its status.
- **Administrators** see every request, then accept or reject it. The requester is emailed the outcome.
- Every important action is written to an append-only **audit trail**.

| Part | Folder | Technology |
|---|---|---|
| API | [`mpft-clinic-space-api`](mpft-clinic-space-api) | ASP.NET Core Web API (.NET 10, C#), EF Core, SQL Server |
| Web app | [`mpft-clinic-space-web`](mpft-clinic-space-web) | React, TypeScript, Vite, Tailwind CSS, styled to the NHS Design System |
| Decisions | [`docs/decisions.md`](docs/decisions.md) | Every decision, assumption and trade-off, with reasons |

**What the brief asks the README to cover, and where it is:**

| Requirement | Section |
|---|---|
| Running the application locally | [1](#1-what-you-need-installed) to [7](#7-try-the-main-journey) |
| Database setup, migrations and seed data | [3. Database](#3-database) |
| Running the automated tests | [9. Automated tests](#9-automated-tests) |
| Demonstrating email notifications | [8. Email notifications](#8-email-notifications) |
| Assumptions, design decisions and trade-offs | [10](#10-design-decisions-assumptions-and-trade-offs), and in full in [`docs/decisions.md`](docs/decisions.md) |
| AI-assisted development tools used | [11. AI-assisted development](#11-ai-assisted-development) |
| Screenshots and other evidence | [Evidence](#evidence) |
| Everything else the handout asks for | [Coverage of the handout](#coverage-of-the-handout) |

## Coverage of the handout

Every item in the exercise handout, and where it is met. Decision numbers (D-, M-, A-) point to [`docs/decisions.md`](docs/decisions.md).

### Core workflow

| Handout asks for | Status | How it is met |
|---|---|---|
| Requester: sign in, create a request, see own requests and their status, open one request | Done | Sign-in page, **New request** form, **My requests** list with status tags, and a request details page. A requester can open only their own requests |
| Administrator: sign in, see all requests, open one, accept or reject | Done | **All requests** list, and a details page with a **Decision** panel (Accept or Reject, with an optional reason). A decision is final |
| Simple username and password sign-in, passwords stored securely, a role on the user | Done | Email and password, BCrypt hashes (work factor 12), a `Role` column (`Requester` or `Admin`) and a cookie session (D-04, D-13, M-03). Microsoft Entra is not built, as the handout says, and is named in the decisions as the live-environment choice |
| Data model: users and roles, regions, sites, buildings, requests, the three statuses, sink, couch and free text | Done | Six tables, with the relationships drawn in the [data model](docs/decisions.md#2-data-model). Regions, sites and buildings (11, 22 and 44) and the 14 users are loaded from the supplied spreadsheet |
| Request form shows the requester's name and email from their account | Done | A read-only "Your details" section |
| Cost code, budget holder name and email | Done | Required fields with length and email-format checks |
| Region, then Site, then Building, as dependent selections | Done | Each list is filled from the one before it, and changing a parent clears its child |
| Start and end date and time | Done | The start must be in the future and the end after the start. Times are UK time (A-11, D-29) |
| Sink required, clinical couch required (Yes or No), optional free text | Done | Yes and No are not pre-selected, so each must be answered. The API requires them too (D-28) |
| Accept placeholder Terms and Conditions before submitting | Done | Placeholder terms and a required checkbox |
| Stored as *Submitted* and shown in My Requests | Done | See the requester video under [Evidence](#evidence) |
| Accept or reject updates the status, **emails the requester**, and updates My Requests | Done | The status and its audit row are saved in one transaction. The email is sent afterwards, and a failure never undoes the decision. See [section 8](#8-email-notifications) |
| Email: configurable SMTP, or a local capture such as a file | Done, both | Always saved as an HTML file, and also sent over SMTP if configured. A test recipient can redirect mail to a real inbox. Delivery through a real SMTP server was not tested |
| An interface for signing in, creating, my requests and details, all requests, and reviewing and deciding | Done | A React single-page app in the NHS Design System style |

### Validation and quality

| Handout asks for | Status | How it is met |
|---|---|---|
| Appropriate form validation | Done | Checked in the browser for quick feedback and again in the API, which is the check that counts. Errors appear in an NHS-style summary above the heading, with a link to each field |
| Basic role-based access control | Done, in three layers | Signed in, role, and ownership. The API enforces all three, not just the screens, and every denial is audited (D-14) |
| Sensible error handling | Done | Clear 400, 401, 403, 404 and 409 answers, one message for any failed sign-in, and a clear message when two admins try to decide the same request |
| Clear documentation and local setup instructions | Done | This README, with the LocalDB database set up automatically, and every decision and assumption in [`docs/decisions.md`](docs/decisions.md) |
| Maintainability and application structure | Done | API: controllers, DTOs, services and entities kept apart. Web: pages, reusable components, services (all API calls) and context (D-17) |
| Automated testing | Done | 128 tests, each checked by deliberately breaking the code. See [section 9](#9-automated-tests) |

### Optional enhancements (all done)

| Handout suggests | Status | How it is met |
|---|---|---|
| Search, filtering or sorting of the administrator list | Done | Search by reference, requester, building, site or region, a status filter and a sort order (D-22) |
| Audit information such as created and updated timestamps | Done, and more | Created and updated times on every request, plus an append-only **audit trail** of sign-ins (including failures), requests created, viewed and decided, emails sent and access denied. It can be filtered by action, user, request number and date |
| Accessibility considerations | Done | Native HTML elements, labelled fields, an error summary that takes focus, NHS focus states, page titles and a skip link (D-19, D-23) |
| Clear separation of concerns | Done | See "Maintainability and application structure" above |

### Beyond the handout

- Protection against cross-site request forgery, and a limit on sign-in attempts (D-26, D-27).
- A decision is made in one atomic step, so two admins cannot both decide the same request (D-07).
- UK clock-change times that do not exist are refused with a clear message (D-29).
- Buttons that call the API show a wait state, so a double click cannot send twice.

### Not covered, on purpose

Sign-up, password reset, editing or cancelling a request, availability or double-booking checks (A-05, A-06, A-10), testing of real SMTP delivery, and Microsoft Entra. Each is explained in the decisions, with its trade-off.

## Evidence

Everything the handout asks to see is in [`docs/Evidences`](docs/Evidences). The file names say what each one shows. The videos have a short caption card before each step.

| Handout asks for | Evidence |
|---|---|
| The login experience | [Sign-in page](docs/Evidences/Login%20page%20-%20Admin.png), [signing in](docs/Evidences/Logging%20in%20Page%20-%20Admin.png), [validation errors](docs/Evidences/Login%20Page%20-%20Error.png). Both videos also start with signing in |
| Creation of a clinical space request | [Video: requester raises a request](docs/Evidences/Requester%20Raising%20Request%20%28captioned%29.mp4) (fills in the form, sees the errors, fixes them and submits) |
| The My Requests view and request statuses | [My requests](docs/Evidences/My%20Requests%20-%20Requester.png), and the same video |
| The administrator request view and accept/reject process | [All requests](docs/Evidences/All%20Requests%20Page%20%28with%20search%2C%20filtering%20%26%20sorting%29%20-%20Admin.png), [filtered and sorted](docs/Evidences/Filtered%20and%20Sorted%20Requests%20-%20Admin.png), [Video: admin accepts and rejects](docs/Evidences/Request%20Approval%20%26%20Rejection%20-%20Administrator%20%28captioned%29.mp4) |
| An email notification, or its development equivalent | Accepted: [screenshot](docs/Evidences/System%20Generated%20Email%20-%20Request%20Acceptance%20%28screenshot%29.png), [PDF](docs/Evidences/Email%20-%20Request%20MPFT-CS-4%20accepted.pdf), [saved file](docs/Evidences/System%20Generated%20Email%20-%20Request%20Acceptance%20-riley.green%40example.nhs.uk.html). Rejected: [screenshot](docs/Evidences/System%20Generated%20Email%20-%20Request%20Rejection%20%28screenshot%29.png), [PDF](docs/Evidences/Email%20-%20Request%20MPFT-CS-3%20rejected.pdf), [saved file](docs/Evidences/System%20Generated%20Email%20-%20Request%20Rejection%20-riley.green%40example.nhs.uk.html) |

Also shown:

| Extra | Evidence |
|---|---|
| Audit trail with filters | [Video: audit trail](docs/Evidences/Audit%20Trail%20-%20Administrator%20%28captioned%29.mp4) |
| Role-based access: a requester cannot open another requester's request | [Access denied screenshot](docs/Evidences/Access%20Denied%20-%20Requester%20-%20Viewing%20other%20requester's%20request%20by%20changing%20url%20parameter.png) |

---

## 1. What you need installed

| Tool | Version | Check with |
|---|---|---|
| .NET SDK | 10.0 or later | `dotnet --version` |
| Node.js | 22.13 or later (20.19 or later also works) | `node --version` |
| SQL Server | LocalDB (see below) | `sqllocaldb info` |

**LocalDB** ships with Visual Studio (the "ASP.NET and web development" workload) and with SQL Server Express. A normal Windows developer machine already has it.

## 2. Get the code

```powershell
git clone https://github.com/Harikaran-KP/mpft-clinic-space.git
cd mpft-clinic-space
```

## 3. Database

You do **not** need to run any SQL script. On first start in the Development environment the API:

1. creates the database `MpftClinicSpace` and its tables (EF Core migrations), then
2. loads the starting data: 11 regions, 22 sites, 44 buildings and 14 users (from the exercise spreadsheet).

It only fills tables that are empty, so it is safe to start the API repeatedly.

### SQL Server LocalDB (nothing to configure)

The default connection string is in `mpft-clinic-space-api/MpftClinicSpace.Api/appsettings.json`:

```
Server=(localdb)\MSSQLLocalDB;Database=MpftClinicSpace;Trusted_Connection=True;TrustServerCertificate=True
```

It uses your Windows login, so there is no password to set.

### Start again from an empty database

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "ALTER DATABASE MpftClinicSpace SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE MpftClinicSpace"
```

The next start of the API recreates and reseeds it.

## 4. Run the API

```powershell
dotnet run --project mpft-clinic-space-api/MpftClinicSpace.Api --launch-profile http
```

Wait for `Now listening on: http://localhost:5179`. The first start takes a few seconds longer, because it creates the database and hashes the 14 passwords.

## 5. Run the web app

In a second terminal:

```powershell
cd mpft-clinic-space-web
npm install
npm run dev
```

Open **http://localhost:5173**. The web app forwards `/api` calls to the API on port 5179, so the browser only ever sees one address (this is also why sign-in cookies work without any CORS setup). If you see **Bad Gateway**, the API is not running.

## 6. Sign in

These are the exercise's sample users. The passwords are public test data and are stored in the database only as BCrypt hashes.

| Role | Emails | Password |
|---|---|---|
| Administrator | `pat.jones`, `aman.singh`, `sam.taylor`, `jordan.brown` `@example.nhs.uk` | `AdminPass!23` |
| Requester | `riley.green`, `alex.evans`, `morgan.wood`, `sara.khan`, `jamie.clarke`, `lee.wilson`, `casey.hughes`, `taylor.patel`, `drew.cooper`, `kai.morris` `@example.nhs.uk` | `Password123!` |

## 7. Try the main journey

1. Sign in as a requester (for example **riley.green@example.nhs.uk**, password in section 6). Open **New request** and submit the empty form to see the validation errors, then complete it (the start must be in the future) and submit. Check **My requests**: the new request shows as *Submitted*.
2. Sign out. Sign in as an administrator (for example **pat.jones@example.nhs.uk**). Open **All requests** (try the search, status filter and sort), open the new request, optionally type a reason, and **Accept** or **Reject** it. A decision is final, and the request's *History* shows what happened.
3. Open **Audit trail** to see every action. Filter by action, user, request number or date.
4. Sign back in as the same requester: the status and the reason now show.

## 8. Email notifications

When an administrator accepts or rejects a request, the requester is sent an email with the outcome and the reason (if one was given).

**Nothing needs to be set up to see these emails.** The sample users have fake `@example.nhs.uk` addresses, so instead of needing a mail server, the API **saves every email as an HTML file** on disk. That file is the email, exactly as it would be sent.

**To see one:**

1. Follow section 7 up to the point where an administrator accepts or rejects a request.
2. Open the folder `mpft-clinic-space-api/MpftClinicSpace.Api/sent-emails/`. It is created the first time an email is sent (and is ignored by git).
3. Open the newest file in a browser. File names start with the date and time, then the recipient, for example `20261201-101530-123-riley.green@example.nhs.uk.html`. To keep a copy as a PDF, print the page to PDF.
4. In the app, the request's **History** and the **Audit trail** show a matching `EmailSent` row, with the user `system`.

**If sending fails**, the decision is still saved and the audit trail records `EmailFailed` with the reason. A mail problem never undoes a decision.

**Optional: send real email.** Both settings go in user secrets, so nothing is stored in git. Restart the API afterwards.

- *Test recipient:* every email goes to your address instead of the requester's, with a "Test mode" note saying who it was meant for.

  ```powershell
  dotnet user-secrets set "Email:TestRecipient" "you@example.com" --project mpft-clinic-space-api/MpftClinicSpace.Api
  ```

- *SMTP:* set `Email:Smtp:Host`, `Email:Smtp:User` and `Email:Smtp:Password` the same way (optional: `Port`, default 587, `EnableSsl`, default true, and `From`). The file is still saved as well.

> **Tested:** the saved file, the test recipient, and a failing SMTP server. **Not tested:** delivery through a real SMTP server.

## 9. Automated tests

There are **128 automated tests**: 76 for the API and 52 for the web app. Neither set needs SQL Server, a browser or any set-up.

**API** (xUnit), from the repo root:

```powershell
dotnet test
```

Stop the API first if it is running, because `dotnet test` rebuilds it and Windows locks the running files.

**Web app** (Vitest and Testing Library), from `mpft-clinic-space-web`:

```powershell
npm test
```

### What they cover

| Area | Examples |
|---|---|
| Rules | A start in the past or an end that is not after the start is refused. UK summer and winter time convert correctly. A decision can be made only once. Request numbers read `MPFT-CS-{Id}`. |
| Access control | Not signed in gives 401. A requester cannot decide a request, read the audit trail, or open another user's request (403). An admin cannot create a request. Each denial is audited exactly once. |
| Sign-in | A wrong password and an unknown email give the same message; failures are audited; the cookie is `HttpOnly` and `SameSite=Strict`; logging out ends the session. |
| Audit trail | Every action writes the right row, filters work, UK calendar days are respected, and the total is reported when more rows match than are shown. |
| Email | The right email goes to the requester (or the test recipient). A failed send does not undo the decision and is recorded as `EmailFailed`. Text typed by users is HTML-escaped. |
| Whole journey | Create, accept, second decision refused, requester sees the result, email sent, audit rows present, all over HTTP against the real app. |
| Web app | The error summary (heading, links, focus), form fields and Yes/No questions, the sign-in and route guards, the header (the role shown for admins, and the tabs for each role), the decision form, and the new request form (dependent dropdowns, every validation message, the data sent). |

### What they do not cover

- **They run on in-memory SQLite, not SQL Server**, so they do not test the migrations or SQL Server's own behaviour. For example, searching the audit trail by user ignores letter case on SQL Server (its default), but SQLite is case sensitive, so that is not tested.
- **Two admins deciding at the same moment** is not tested in parallel. A second decision made after the first is. The one-statement update that makes the parallel case safe was checked by hand with `curl` (see `docs/decisions.md`, M-09 and M-21).
- **No end-to-end browser tests**, no visual checks, and no real SMTP delivery.

To check that every test can fail, 186 deliberate breaks were made, one at a time, in throwaway copies of the code (for example allowing a second decision, skipping the ownership check, switching off HTML escaping, ignoring summer time, pre-selecting a Yes/No answer). For each test, the breaks that fail it were listed. That found weak spots, which were then fixed: an API test that no single break could fail, a case that only tested ASP.NET itself, behaviours that no test noticed (such as the UK-to-UTC conversion on a new request, which a winter date hides), and tests that worked out their expected value with the code being tested. **185 of the 186 breaks are now caught.** The one that is not (trimming spaces from the sign-in email) cannot be seen from a test, because a browser's email field removes the spaces itself. One API test, `WhenNotSignedIn_CreatingARequestReturns401`, fails only if two guards are removed together, and is marked as weak in the code.

## 10. Design decisions, assumptions and trade-offs

The full list, with the alternatives considered, is in **[`docs/decisions.md`](docs/decisions.md)**. The ones that matter most:

- **Stack:** React + TypeScript and ASP.NET Core / SQL Server, matching the team's core stack. A single-page app talking to its own API.
- **Sign-in:** cookie authentication (`HttpOnly`, `SameSite=Strict`) with BCrypt-hashed passwords. Production would use Microsoft Entra, as per the exercise handout document.
- **Extra protection:** calls that change data must carry a custom header (against cross-site request forgery), sign-in is limited to 10 attempts a minute per IP address, and the API itself requires every answer the form requires.
- **Access control in three layers:** signed in, role (`Admin` / `Requester`), and ownership (a requester can only open their own requests). The API enforces all of it; hiding links in the web app is only a convenience.
- **A decision is final:** one SQL statement checks the status and changes it, so two admins cannot both decide the same request. Only requests still *Submitted* can be decided.
- **Audit trail:** an append-only table written in the same transaction as the change it records. It covers sign-ins (including failures), request created, viewed by an admin, accepted, rejected, access denied, and every email. Only admins can see it.
- **Request numbers** are the database `Id`, shown as `MPFT-CS-{Id}`, and are not stored separately.
- **Times** are stored as UTC and entered and shown as UK time (Europe/London). The screens assume users are in the UK.
- **Data model:** `Users`, `Regions`, `Sites`, `Buildings`, `Requests`, `AuditLogs`. A request points only at its building; site and region follow from it.
- **Scope kept small on purpose:** no sign-up, password reset, editing or cancelling a request, availability or double-booking checks, or paging on the audit trail (it shows the newest 200 and the total).
- **NHS Design System:** colours, focus states, error summary, form patterns and accessibility were checked against the NHS service manual and built with Tailwind and plain HTML elements. It is "in the style of" the NHS Design System, not the official components.

## 11. AI-assisted development

Claude Code (Anthropic) was used throughout: to scaffold and draft code, to review it, to write documentation, and to check the UI against the NHS service manual. I (the author) chose the stack and scope, made and approved every decision recorded in `docs/decisions.md`, and reviewed the code. Output was checked by running it: API behaviour with `curl` (including access rules and two admins deciding at the same moment), and the screens in a browser. The working rules given to the assistant are in [`CLAUDE.md`](CLAUDE.md).

## 12. Troubleshooting

| Problem | Likely cause and fix |
|---|---|
| `Bad Gateway` in the browser | The API is not running. Start it (step 4). |
| API stops with *"specified LocalDB instance does not exist"* or a login error | LocalDB is not installed or not usable. Install it (it comes with Visual Studio or SQL Server Express), or point the connection string at another SQL Server. |
| `Failed to determine the https port for redirect` | A normal warning when running over plain HTTP. Ignore it. |
| Audit trail or lists are empty after pulling new code | Restart the API: the running copy is older than the web app. |
| Port 5173 or 5179 already in use | Stop the other program, or change the port in `vite.config.ts` / `launchSettings.json`. |
