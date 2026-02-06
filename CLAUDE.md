# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build and Run Commands

```bash
# Restore packages
dotnet restore

# Build
dotnet build

# Run (HTTP on localhost:5050)
dotnet run --project Survey.Web

# Run with HTTPS (localhost:7139)
dotnet run --project Survey.Web --launch-profile https
```

There are no test projects or linting tools configured yet.

## Architecture

This is an ASP.NET Core Razor Pages application targeting .NET 10.0.

**Solution structure:** Single solution (`Survey.slnx`) with one project (`Survey.Web`).

**Request pipeline** (configured in `Survey.Web/Program.cs`): Exception handling → HSTS → HTTPS redirection → Routing → Authorization → Static assets → Razor Pages.

**Razor Pages pattern:** Pages live in `Survey.Web/Pages/` and are auto-routed by filename (e.g., `Index.cshtml` → `/`, `Privacy.cshtml` → `/Privacy`). Each page has a codebehind `PageModel` class (e.g., `IndexModel`) in the corresponding `.cshtml.cs` file. Handler methods follow the `OnGet()`/`OnPost()` convention.

**Shared layout:** `Pages/Shared/_Layout.cshtml` is the master template. Files prefixed with `_` are shared partials or configuration (`_ViewImports.cshtml`, `_ViewStart.cshtml`, `_ValidationScriptsPartial.cshtml`).

**Static assets:** Served from `Survey.Web/wwwroot/` via `MapStaticAssets()`. Includes Bootstrap 5, jQuery, and jQuery Validation libraries under `wwwroot/lib/`. Custom styles in `wwwroot/css/site.css`, custom JS in `wwwroot/js/site.js`.

## Key Conventions

- Nullable reference types are enabled (`<Nullable>enable</Nullable>`)
- Implicit usings are enabled (no need to import System.* namespaces)
- Tag Helpers are used in Razor templates (`asp-page`, `asp-append-version`, etc.)
- CSS scoping: layout-specific styles go in `_Layout.cshtml.css` alongside the layout file
