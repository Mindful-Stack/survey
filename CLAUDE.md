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

This is an ASP.NET Core Razor Pages application targeting .NET 10.0. It implements an anonymous survey system where users fill in text-based surveys stored in SQL Server.

**Solution structure:** `Survey.slnx` with two projects: `Survey.Web` (app) and `Survey.Tests` (xUnit tests).

**Data layer:** EF Core with SQL Server. `Survey.Web/Data/SurveyDbContext.cs` exposes `DbSet<SurveyForm>`, `DbSet<Question>`, and `DbSet<Response>`. Migrations live in `Survey.Web/Migrations/`. Seed data in `Survey.Web/Data/SeedData.cs` runs on startup.

**Entity naming:** The survey entity is named `SurveyForm` (not `Survey`) to avoid collision with the `Survey.Web` namespace. The DbSet is `SurveyForms`.

**Request pipeline** (configured in `Survey.Web/Program.cs`): DbContext registration → Auto-migrate + seed on startup → Exception handling → HSTS → HTTPS redirection → Routing → Authorization → Static assets → Razor Pages.

**Page flow:**
- `/` (Index) — lists active surveys
- `/Survey/{id}` — displays survey form, handles submission via POST
- `/ThankYou` — confirmation after submission

**Razor Pages pattern:** Pages live in `Survey.Web/Pages/` and are auto-routed by filename. Each page has a codebehind `PageModel` class. Handler methods follow the `OnGetAsync()`/`OnPostAsync()` convention.

**Shared layout:** `Pages/Shared/_Layout.cshtml` is the master template. Files prefixed with `_` are shared partials or configuration.

**Static assets:** Served from `Survey.Web/wwwroot/` via `MapStaticAssets()`. Includes Bootstrap 5, jQuery, and jQuery Validation libraries under `wwwroot/lib/`.

## Testing

Tests use xUnit with EF Core's SQLite in-memory provider. The shared helper `Survey.Tests/Helpers/TestDbContext.cs` creates isolated in-memory database contexts for each test. PageModel classes are tested by instantiating them directly with a test DbContext — no need for integration test infrastructure.

## Key Conventions

- Nullable reference types are enabled (`<Nullable>enable</Nullable>`)
- Implicit usings are enabled (no need to import System.* namespaces)
- Tag Helpers are used in Razor templates (`asp-page`, `asp-append-version`, etc.)
- CSS scoping: layout-specific styles go in `_Layout.cshtml.css` alongside the layout file
- Primary constructors used for dependency injection in PageModels
