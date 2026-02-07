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

See [docs/architecture.md](docs/architecture.md) for system diagrams and data model.

This is an ASP.NET Core Razor Pages app (.NET 10.0) implementing an anonymous survey system with an authenticated admin interface. Users fill in text-based surveys stored in SQL Server. Survey responses are anonymous (no user accounts or tracking for respondents).

**Solution:** `Survey.slnx` with two projects — `Survey.Web` (app) and `Survey.Tests` (xUnit).

**Data layer:** EF Core with SQL Server. `SurveyDbContext` extends `IdentityDbContext<IdentityUser>` and exposes three app DbSets: `SurveyForms`, `Questions`, `Responses`. Migrations in `Survey.Web/Migrations/`. Seed data in `SeedData.cs` runs on startup.

**Entity naming:** The survey entity is `SurveyForm` (not `Survey`) to avoid collision with the `Survey.Web` namespace.

**Public page flow:**
- `/` (Index) — lists active surveys
- `/Survey/{id}` — displays survey form, handles submission via POST
- `/ThankYou` — confirmation after submission

**Admin page flow (all under `/Admin`, requires authentication):**
- `/Admin/Login` — login page (`[AllowAnonymous]`)
- `/Admin` (Index) — lists all surveys with status, question/response counts, action buttons
- `/Admin/Create` — create new survey with dynamic question form
- `/Admin/Edit/{id}` — edit survey (read-only if survey has responses)
- `/Admin/ToggleActive/{id}` — POST-only, flips `IsActive`
- `/Admin/Results/{id}` — response statistics with Chart.js visualization
- `/Admin/Logout` — POST-only sign out

**Authentication:** ASP.NET Core Identity with folder-level authorization (`AuthorizeFolder("/Admin")`). Default admin: `admin@example.com` / `ChangeMe123!` (seeded on startup). Cookie auth with `LoginPath = "/Admin/Login"`.

**Layout chain:** Admin pages use `_AdminLayout.cshtml` (dark navbar with admin nav) which extends `_Layout.cshtml` (Bootstrap 5 site layout). Login page overrides back to `_Layout.cshtml` directly.

**Startup pipeline** (in `Program.cs`): Register services (Razor Pages with auth conventions, DbContext, Identity) → auto-migrate DB → seed data + admin user → middleware (exception handling, HSTS, HTTPS, routing, authentication, authorization, static assets, Razor Pages).

**Form binding:** The survey form uses `Dictionary<int, string> Answers` with `[BindProperty]`. Textareas are named `Answers[{questionId}]` so ASP.NET model binding populates the dictionary automatically. Admin create/edit forms use `List<string> Questions` bound by DOM order with `name="Questions"`.

**Submission grouping:** Each form submission generates a `Guid` stored as `SubmissionGroupId` on every `Response` record, tying answers from one submission together without identifying the user.

**Edit protection:** Surveys that have received responses cannot be edited. The edit page checks `HasResponses` on both GET (shows read-only view) and POST (server-side guard that silently redirects).

## Testing

Tests use xUnit with EF Core's SQLite in-memory provider. `Survey.Tests/Helpers/TestDbContext.cs` creates isolated in-memory database contexts. PageModels are tested by direct instantiation with a test DbContext — no HTTP host needed. Identity-dependent tests (e.g., `AdminSeedDataTests`) build a mini DI container with Identity services + SQLite.

**Known quirk:** EF Core filtered `Include` ordering (`.Include(s => s.Questions.OrderBy(...))`) is not reliable with SQLite in-memory. Use explicit in-memory re-sort after loading.

## Key Conventions

- Nullable reference types enabled
- Implicit usings enabled
- Primary constructors for DI in PageModels: `public class IndexModel(SurveyDbContext context) : PageModel`
- Tag Helpers in Razor templates (`asp-page`, `asp-route-id`, `asp-append-version`)
- No service layer — PageModels talk directly to `SurveyDbContext`
- Admin survey management via CRUD pages; seed data provides initial sample survey
