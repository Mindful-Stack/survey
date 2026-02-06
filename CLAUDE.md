# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build, Run, and Test Commands

```bash
# Restore packages
dotnet restore

# Build
dotnet build

# Run (HTTP on localhost:5050)
dotnet run --project Survey.Web

# Run with HTTPS (localhost:7139)
dotnet run --project Survey.Web --launch-profile https

# Run all tests
dotnet test

# Run a single test class
dotnet test --filter "SurveyPageTests"

# Run a single test method
dotnet test --filter "SurveyPageTests.OnGetAsync_ValidId_LoadsSurveyWithQuestions"

# Add a new EF Core migration
cd Survey.Web && dotnet ef migrations add <MigrationName>
```

## Architecture

See [docs/architecture.md](docs/architecture.md) for full system architecture with diagrams.

This is an ASP.NET Core Razor Pages app (.NET 10.0) implementing an anonymous survey system. Users fill in text-based surveys stored in SQL Server. No authentication, no tracking.

**Solution:** `Survey.slnx` with two projects — `Survey.Web` (app) and `Survey.Tests` (xUnit).

**Data layer:** EF Core with SQL Server. `SurveyDbContext` exposes three DbSets: `SurveyForms`, `Questions`, `Responses`. Migrations in `Survey.Web/Migrations/`. Seed data in `SeedData.cs` runs on startup.

**Entity naming:** The survey entity is `SurveyForm` (not `Survey`) to avoid collision with the `Survey.Web` namespace.

**Page flow:**
- `/` (Index) — lists active surveys
- `/Survey/{id}` — displays survey form, handles submission via POST
- `/ThankYou` — confirmation after submission

**Startup pipeline** (in `Program.cs`): Register services → auto-migrate DB → seed data → middleware (exception handling, HSTS, HTTPS, routing, auth, static assets, Razor Pages).

**Form binding:** The survey form uses `Dictionary<int, string> Answers` with `[BindProperty]`. Textareas are named `Answers[{questionId}]` so ASP.NET model binding populates the dictionary automatically.

**Submission grouping:** Each form submission generates a `Guid` stored as `SubmissionGroupId` on every `Response` record, tying answers from one submission together without identifying the user.

## Testing

Tests use xUnit with EF Core's SQLite in-memory provider. `Survey.Tests/Helpers/TestDbContext.cs` creates isolated in-memory database contexts. PageModels are tested by direct instantiation with a test DbContext — no HTTP host needed.

**Known quirk:** EF Core filtered `Include` ordering (`.Include(s => s.Questions.OrderBy(...))`) is not reliable with SQLite in-memory. Use explicit in-memory re-sort after loading.

## Key Conventions

- Nullable reference types enabled
- Implicit usings enabled
- Primary constructors for DI in PageModels: `public class IndexModel(SurveyDbContext context) : PageModel`
- Tag Helpers in Razor templates (`asp-page`, `asp-route-id`, `asp-append-version`)
- Surveys are managed via seed data or direct DB inserts — no admin UI
