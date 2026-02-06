# Survey Application Design

## Overview

A simple anonymous survey application built on the existing ASP.NET Core Razor Pages project (Survey.Web, .NET 10.0). Surveys are seeded into a SQL Server database. Anonymous users visit a survey URL, answer text questions, and submit. No authentication, no tracking, unlimited submissions.

## Data Model

Three tables:

**Survey** — top-level container for a set of questions.
- `Id` (int, PK)
- `Title` (string)
- `Description` (string, nullable)
- `IsActive` (bool)

**Question** — belongs to a survey, displayed in order.
- `Id` (int, PK)
- `SurveyId` (int, FK -> Survey)
- `Text` (string)
- `DisplayOrder` (int)

**Response** — one per question per submission.
- `Id` (int, PK)
- `QuestionId` (int, FK -> Question)
- `AnswerText` (string)
- `SubmittedAt` (DateTime)
- `SubmissionGroupId` (Guid) — ties all answers from one form submission together

## Project Structure

All code lives in `Survey.Web`. No separate projects, API layers, or service abstractions.

```
Survey.Web/
├── Data/
│   ├── SurveyDbContext.cs          — EF Core DbContext with DbSets
│   └── SeedData.cs                 — Populates sample surveys on first run
├── Models/
│   ├── Survey.cs
│   ├── Question.cs
│   └── Response.cs
├── Pages/
│   ├── Index.cshtml / .cshtml.cs   — Lists active surveys
│   ├── Survey.cshtml / .cshtml.cs  — Displays survey form, handles submission
│   └── ThankYou.cshtml / .cshtml.cs — Confirmation page after submit
└── Program.cs                      — Registers DbContext, runs seed data + migrations
```

## Page Flow

1. **Index** (`/`) — lists all active surveys with links.
2. **Survey** (`/Survey/{id}`) — `OnGet` loads the survey and questions. Renders each question as a label + textarea. All fields required.
3. **Survey OnPost** — generates a `SubmissionGroupId` (Guid), creates one `Response` per question, saves in a single `SaveChangesAsync()`, redirects to ThankYou.
4. **ThankYou** (`/ThankYou`) — static confirmation message with link back to survey list.

## Database Setup

**Provider:** SQL Server via EF Core (`Microsoft.EntityFrameworkCore.SqlServer`).

**Connection string** (appsettings.json):
```json
"ConnectionStrings": {
  "SurveyDb": "Server=(localdb)\\mssqllocaldb;Database=SurveyDb;Trusted_Connection=true"
}
```

**Migrations:** EF Core migrations for schema creation. `context.Database.Migrate()` called on startup to auto-apply pending migrations.

**Seed data:** `SeedData.Initialize()` runs on startup. If no surveys exist, inserts a sample survey with 3-4 questions.

## NuGet Packages

- `Microsoft.EntityFrameworkCore.SqlServer`
- `Microsoft.EntityFrameworkCore.Tools`

## Validation

- Server-side: `[Required]` attributes on form fields, standard ASP.NET model validation.
- Client-side: jQuery Validation Unobtrusive (already in the project).

## Design Decisions

- **No admin UI** — surveys are defined in seed data or inserted directly into the database.
- **Text-only questions** — single textarea type for all questions.
- **No results page** — responses are queried directly from the database.
- **No submission limits** — fully anonymous, no cookies or tracking.
- **No separate layers** — PageModels talk directly to DbContext. Appropriate for this scale.
