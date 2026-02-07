# System Architecture

## Overview

An anonymous survey application built with ASP.NET Core Razor Pages and Entity Framework Core. Users browse available surveys, fill in text answers, and submit — fully anonymous with no tracking. Administrators log in via ASP.NET Core Identity to create/edit surveys, toggle activation, and view results. Data is stored in SQL Server.

## System Diagram

```
Browser (Public)
  │
  ├── GET /                  ──→  IndexModel        ──→  SurveyDbContext  ──→  SQL Server
  │                                (list active           (EF Core)            [SurveyForms]
  │                                 surveys)                                   [Questions]
  │
  ├── GET /Survey/{id}       ──→  SurveyModel       ──→  SurveyDbContext  ──→  SQL Server
  │                                (load survey +         (EF Core)            [SurveyForms]
  │                                 questions)                                 [Questions]
  │
  ├── POST /Survey/{id}      ──→  SurveyModel       ──→  SurveyDbContext  ──→  SQL Server
  │                                (save responses)       (EF Core)            [Responses]
  │
  └── GET /ThankYou          ──→  ThankYouModel
                                   (static page)

Browser (Admin — authenticated via Identity cookie)
  │
  ├── GET/POST /Admin/Login  ──→  LoginModel        ──→  SignInManager    ──→  [AspNetUsers]
  │                                [AllowAnonymous]
  │
  ├── POST /Admin/Logout     ──→  LogoutModel       ──→  SignInManager
  │
  ├── GET /Admin             ──→  AdminIndexModel   ──→  SurveyDbContext  ──→  SQL Server
  │                                (list all surveys      (EF Core)            [SurveyForms]
  │                                 with counts)                               [Questions]
  │                                                                            [Responses]
  │
  ├── GET/POST /Admin/Create ──→  CreateModel       ──→  SurveyDbContext  ──→  SQL Server
  │                                (new survey +          (EF Core)            [SurveyForms]
  │                                 questions)                                 [Questions]
  │
  ├── GET/POST /Admin/Edit/  ──→  EditModel         ──→  SurveyDbContext  ──→  SQL Server
  │              {id}              (update survey;        (EF Core)            [SurveyForms]
  │                                 read-only if                               [Questions]
  │                                 has responses)                             [Responses]
  │
  ├── POST /Admin/ToggleActive/ → ToggleActiveModel ──→  SurveyDbContext  ──→  SQL Server
  │              {id}              (flip IsActive)        (EF Core)            [SurveyForms]
  │
  └── GET /Admin/Results/{id}──→  ResultsModel      ──→  SurveyDbContext  ──→  SQL Server
                                   (load survey +         (EF Core)            [SurveyForms]
                                    questions +                                [Questions]
                                    responses,                                 [Responses]
                                    compute stats)
```

## Data Model

```
┌──────────────────┐       ┌──────────────────┐       ┌──────────────────────┐
│    SurveyForm    │       │     Question     │       │      Response        │
├──────────────────┤       ├──────────────────┤       ├──────────────────────┤
│ Id          (PK) │──┐    │ Id          (PK) │──┐    │ Id              (PK) │
│ Title            │  │    │ SurveyFormId(FK) │  │    │ QuestionId      (FK) │
│ Description (?)  │  │    │ Text             │  │    │ AnswerText           │
│ IsActive         │  │    │ DisplayOrder     │  │    │ SubmittedAt          │
│ Questions   [*]  │  │    │ Responses   [*]  │  │    │ SubmissionGroupId    │
└──────────────────┘  │    └──────────────────┘  │    └──────────────────────┘
                      │                          │
                      └── 1:many ─────────┘      └── 1:many ─────────────┘

ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, etc.) managed by IdentityDbContext.
```

**SurveyForm** is the top-level container. It has a title, optional description, and an active/inactive flag. Only active surveys are visible to public users.

**Question** belongs to a SurveyForm. `DisplayOrder` controls the rendering sequence on the form. `Text` is the question label shown to the user.

**Response** stores one answer per question per submission. `SubmissionGroupId` (a Guid) ties together all answers from a single form submission, allowing you to correlate responses without identifying the user. `SubmittedAt` records when the submission happened (UTC).

The entity is named `SurveyForm` (not `Survey`) to avoid collision with the `Survey.Web` namespace.

## Authentication & Authorization

ASP.NET Core Identity provides cookie-based authentication for the admin area.

- `SurveyDbContext` extends `IdentityDbContext<IdentityUser>`, so Identity tables live alongside app tables
- `AuthorizeFolder("/Admin")` protects all admin pages; `AllowAnonymousToPage("/Admin/Login")` exempts the login page
- `ConfigureApplicationCookie` sets `LoginPath = "/Admin/Login"` — unauthenticated requests to admin pages redirect there
- `SeedData.InitializeAdmin()` creates a default admin user (`admin@example.com` / `ChangeMe123!`) on startup, idempotent via `FindByEmailAsync`
- Middleware order: `UseAuthentication()` before `UseAuthorization()`

## Request Flow

### Viewing a survey

1. User visits `/Survey/3`
2. `SurveyModel.OnGetAsync(3)` runs
3. EF Core loads `SurveyForm` with ID 3 and its `Questions` (ordered by `DisplayOrder`)
4. If the survey doesn't exist or `IsActive` is false, returns 404
5. Razor template renders a `<form>` with a `<textarea>` per question
6. Each textarea has `name="Answers[{questionId}]"` for model binding

### Submitting responses

1. User fills in all textareas and clicks Submit
2. `SurveyModel.OnPostAsync(3)` runs
3. ASP.NET model binding populates `Dictionary<int, string> Answers` from the form data (key = question ID, value = answer text)
4. A new `Guid` is generated as the `SubmissionGroupId`
5. One `Response` entity is created per question, all sharing the same `SubmissionGroupId` and `SubmittedAt` timestamp
6. All responses are saved in a single `SaveChangesAsync()` call
7. User is redirected to `/ThankYou`

### Admin: creating a survey

1. Admin navigates to `/Admin/Create`, fills in title, description, and questions
2. Questions use `name="Questions"` inputs — DOM order determines `DisplayOrder`
3. Client-side JS (`admin-questions.js`) handles add/remove/reorder of question rows
4. `CreateModel.OnPostAsync` filters empty strings, validates title + at least one question
5. Creates `SurveyForm` with `IsActive = true` and `Question` entities with sequential `DisplayOrder`

### Admin: editing a survey

1. `EditModel.OnGetAsync(id)` loads the survey and checks `HasResponses` via `context.Responses.AnyAsync(r => r.Question.SurveyFormId == id)`
2. If the survey has responses, the form renders with `disabled` inputs and an explanation message
3. If editable, POST replaces all questions (removes old, creates new) and updates title/description
4. POST re-checks `HasResponses` as a server-side guard — if responses exist, it silently redirects without saving

## Razor Layout Chain

```
Pages/_ViewStart.cshtml           → Layout = "_Layout"
Pages/Shared/_Layout.cshtml       → Bootstrap 5, navbar (Home, Privacy), footer, Scripts section

Pages/Admin/_ViewStart.cshtml     → Layout = "_AdminLayout"  (overrides for Admin folder)
Pages/Admin/_AdminLayout.cshtml   → extends _Layout; adds dark admin navbar (All Surveys, Create New, Logout)

Pages/Admin/Login.cshtml          → overrides Layout = "_Layout" directly (no admin nav before login)
```

## Startup Pipeline

Configured in `Program.cs`:

1. **Service registration** — Razor Pages (with `AuthorizeFolder`/`AllowAnonymousToPage` conventions), `SurveyDbContext` (SQL Server), Identity (`AddIdentity<IdentityUser, IdentityRole>` + EF stores), cookie config
2. **Auto-migrate** — `context.Database.Migrate()` applies pending EF Core migrations
3. **Seed data** — `SeedData.Initialize()` inserts a sample survey if the database is empty; `SeedData.InitializeAdmin()` creates default admin user
4. **Middleware** — Exception handling, HSTS, HTTPS redirection, routing, authentication, authorization, static assets, Razor Pages

## Project Structure

```
Survey.slnx                        Solution file
│
├── Survey.Web/                    ASP.NET Core application
│   ├── Data/
│   │   ├── SurveyDbContext.cs     EF Core DbContext (IdentityDbContext + 3 app DbSets)
│   │   └── SeedData.cs           Idempotent seed: sample survey + admin user
│   ├── Models/
│   │   ├── Survey.cs              SurveyForm entity
│   │   ├── Question.cs            Question entity
│   │   └── Response.cs            Response entity
│   ├── Migrations/                EF Core migration files
│   ├── Pages/
│   │   ├── Index.cshtml(.cs)      Lists active surveys (public)
│   │   ├── Survey.cshtml(.cs)     Survey form + submission handler (public)
│   │   ├── ThankYou.cshtml(.cs)   Post-submission confirmation (public)
│   │   ├── Admin/
│   │   │   ├── _ViewStart.cshtml  Sets admin layout
│   │   │   ├── _AdminLayout.cshtml Admin nav bar (extends _Layout)
│   │   │   ├── Login.cshtml(.cs)  Admin login ([AllowAnonymous])
│   │   │   ├── Logout.cshtml(.cs) Admin logout (POST-only)
│   │   │   ├── Index.cshtml(.cs)  Survey list with counts and actions
│   │   │   ├── Create.cshtml(.cs) Create survey with dynamic question form
│   │   │   ├── Edit.cshtml(.cs)   Edit survey (read-only if has responses)
│   │   │   ├── ToggleActive.cshtml(.cs) Flip IsActive (POST-only)
│   │   │   └── Results.cshtml(.cs) Survey results with Chart.js visualization
│   │   ├── Error.cshtml(.cs)      Error page
│   │   ├── Privacy.cshtml(.cs)    Privacy policy (scaffold default)
│   │   └── Shared/
│   │       ├── _Layout.cshtml     Master page template (Bootstrap 5)
│   │       └── _ValidationScriptsPartial.cshtml
│   ├── wwwroot/
│   │   ├── js/admin-questions.js  Client-side add/remove/reorder questions
│   │   └── ...                    CSS, Bootstrap, jQuery, Chart.js
│   ├── Program.cs                 App startup, Identity config, middleware
│   └── appsettings.json           Connection string and logging config
│
└── Survey.Tests/                  xUnit test project
    ├── Helpers/
    │   └── TestDbContext.cs        Creates SQLite in-memory DbContext
    ├── Models/
    │   └── SurveyEntityTests.cs    Entity initialization tests
    ├── Data/
    │   ├── SurveyDbContextTests.cs Insert/retrieve tests
    │   ├── SeedDataTests.cs        Seed idempotency tests
    │   └── AdminSeedDataTests.cs   Admin user seed tests (uses Identity DI container)
    └── Pages/
        ├── IndexPageTests.cs       Index page logic tests
        ├── SurveyPageTests.cs      Survey form GET/POST tests
        └── Admin/
            ├── AdminIndexPageTests.cs  Admin survey list tests
            ├── CreatePageTests.cs      Create survey tests
            ├── EditPageTests.cs        Edit survey + response locking tests
            ├── ToggleActivePageTests.cs Toggle active/inactive tests
            └── ResultsPageTests.cs     Results page logic tests
```

## Testing Strategy

Tests use **xUnit** with **EF Core's SQLite in-memory provider**. The `TestDbContext.Create()` helper opens a SQLite in-memory connection, creates the schema via `EnsureCreated()`, and returns a `SurveyDbContext`. Each test gets an isolated database.

PageModel classes are tested by instantiating them directly with a test `SurveyDbContext` — no HTTP server, no integration test host. This tests the actual EF Core query logic (not mocks) while staying fast.

Identity-dependent tests (e.g., `AdminSeedDataTests`) build a mini DI container with `ServiceCollection` + `AddIdentity` + `AddEntityFrameworkStores` + SQLite to get a real `UserManager<IdentityUser>`.

**Known quirk:** EF Core's filtered `Include` ordering (`.Include(s => s.Questions.OrderBy(...))`) is not reliable with the SQLite in-memory provider. The `SurveyModel.OnGetAsync` and `ResultsModel.OnGetAsync` methods apply explicit in-memory re-sorts after loading to ensure consistent question ordering across all providers.

## Key Design Decisions

- **Anonymous respondents** — survey submissions are anonymous; no user accounts, no cookies, no tracking for public users
- **Authenticated admin** — ASP.NET Core Identity with cookie auth; folder-level authorization on `/Admin`
- **Edit protection** — surveys with responses are locked from editing (checked on both GET and POST)
- **Text-only questions** — all questions use a single textarea input type
- **Results visualization** — `/Admin/Results/{id}` displays summary stats, submissions-over-time bar chart (Chart.js), and all text responses grouped by question
- **No service layer** — PageModels talk directly to `SurveyDbContext`; appropriate for this scale
- **`SubmissionGroupId`** — a Guid that groups all responses from one form submission without identifying the user
- **Auto-migrate on startup** — `Database.Migrate()` runs every startup, so the database is created and updated automatically
- **Dynamic question form** — client-side JS (`admin-questions.js`) for add/remove/reorder; all inputs share `name="Questions"` so DOM order maps to `List<string>` binding and determines `DisplayOrder`
