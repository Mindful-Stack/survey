# System Architecture

## Overview

An anonymous survey application built with ASP.NET Core Razor Pages and Entity Framework Core. Users browse available surveys, fill in text answers, and submit. No authentication, no tracking — fully anonymous. Data is stored in SQL Server.

## System Diagram

```
Browser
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
```

**SurveyForm** is the top-level container. It has a title, optional description, and an active/inactive flag. Only active surveys are visible to users.

**Question** belongs to a SurveyForm. `DisplayOrder` controls the rendering sequence on the form. `Text` is the question label shown to the user.

**Response** stores one answer per question per submission. `SubmissionGroupId` (a Guid) ties together all answers from a single form submission, allowing you to correlate responses without identifying the user. `SubmittedAt` records when the submission happened (UTC).

The entity is named `SurveyForm` (not `Survey`) to avoid collision with the `Survey.Web` namespace.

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

## Startup Pipeline

Configured in `Program.cs`:

1. **Service registration** — Razor Pages + `SurveyDbContext` (SQL Server)
2. **Auto-migrate** — `context.Database.Migrate()` applies pending EF Core migrations
3. **Seed data** — `SeedData.Initialize()` inserts a sample survey if the database is empty
4. **Middleware** — Exception handling, HSTS, HTTPS redirection, routing, authorization, static assets, Razor Pages

## Project Structure

```
Survey.slnx                        Solution file
│
├── Survey.Web/                    ASP.NET Core application
│   ├── Data/
│   │   ├── SurveyDbContext.cs     EF Core DbContext (3 DbSets)
│   │   └── SeedData.cs           Idempotent seed data on startup
│   ├── Models/
│   │   ├── Survey.cs              SurveyForm entity
│   │   ├── Question.cs            Question entity
│   │   └── Response.cs            Response entity
│   ├── Migrations/                EF Core migration files
│   ├── Pages/
│   │   ├── Index.cshtml(.cs)      Lists active surveys
│   │   ├── Survey.cshtml(.cs)     Survey form + submission handler
│   │   ├── ThankYou.cshtml(.cs)   Post-submission confirmation
│   │   ├── Error.cshtml(.cs)      Error page
│   │   ├── Privacy.cshtml(.cs)    Privacy policy (scaffold default)
│   │   └── Shared/
│   │       ├── _Layout.cshtml     Master page template (Bootstrap 5)
│   │       └── _ValidationScriptsPartial.cshtml
│   ├── wwwroot/                   Static assets (CSS, JS, Bootstrap, jQuery)
│   ├── Program.cs                 App startup and middleware config
│   └── appsettings.json           Connection string and logging config
│
└── Survey.Tests/                  xUnit test project
    ├── Helpers/
    │   └── TestDbContext.cs        Creates SQLite in-memory DbContext
    ├── Models/
    │   └── SurveyEntityTests.cs    Entity initialization tests
    ├── Data/
    │   ├── SurveyDbContextTests.cs Insert/retrieve tests
    │   └── SeedDataTests.cs        Seed idempotency tests
    └── Pages/
        ├── IndexPageTests.cs       Index page logic tests
        └── SurveyPageTests.cs      Survey form GET/POST tests
```

## Testing Strategy

Tests use **xUnit** with **EF Core's SQLite in-memory provider**. The `TestDbContext.Create()` helper opens a SQLite in-memory connection, creates the schema via `EnsureCreated()`, and returns a `SurveyDbContext`. Each test gets an isolated database.

PageModel classes are tested by instantiating them directly with a test `SurveyDbContext` — no HTTP server, no integration test host. This tests the actual EF Core query logic (not mocks) while staying fast.

**Known quirk:** EF Core's filtered `Include` ordering (`.Include(s => s.Questions.OrderBy(...))`) is not reliable with the SQLite in-memory provider. The `SurveyModel.OnGetAsync` method applies an explicit in-memory re-sort after loading to ensure consistent question ordering across all providers.

## Key Design Decisions

- **No authentication** — surveys are anonymous; no user accounts, no cookies, no tracking
- **No admin UI** — surveys are defined in seed data or inserted directly into the database
- **Text-only questions** — all questions use a single textarea input type
- **No results page** — query responses directly from the database
- **No service layer** — PageModels talk directly to `SurveyDbContext`; appropriate for this scale
- **`SubmissionGroupId`** — a Guid that groups all responses from one form submission without identifying the user
- **Auto-migrate on startup** — `Database.Migrate()` runs every startup, so the database is created and updated automatically
