# Admin Interface Design

## Overview

Add a protected admin area to the survey app for managing surveys. Admins can create, edit, and deactivate surveys. No results viewing or export — that comes later.

## Authentication

- ASP.NET Core Identity with `IdentityUser` (no custom user entity).
- Identity tables stored in the existing `SurveyDbContext` database.
- No registration UI. Admin accounts created exclusively via seed data (e.g. `admin@example.com` / `ChangeMe123!`).
- Login page at `/Admin/Login`. Logout is a POST-only action.
- No "forgot password" or "remember me" flows.

## Data Layer Changes

- `SurveyDbContext` inherits from `IdentityDbContext` instead of `DbContext`. New EF Core migration for Identity schema.
- `SeedData.cs` gets a new method to create the default admin user via `UserManager<IdentityUser>`.
- No changes to existing entities (`SurveyForm`, `Question`, `Response`).

## Admin Pages

All pages live under `/Admin`. Protected with folder-level `[Authorize]` via `AddRazorPages(options => options.AuthorizeFolder("/Admin"))`. Login page excluded with `[AllowAnonymous]`.

### `/Admin` (Index)

- Table of all surveys (active and inactive).
- Columns: title, active/inactive status, question count, response count.
- Action links per row: Edit (if no responses), Activate/Deactivate toggle.
- "Create New" button at the top.

### `/Admin/Create`

- Single-page form: title, description (optional), dynamic questions list.
- JavaScript handles add/remove/reorder of questions inline.
- Each question row has a text input, remove button, and up/down reorder buttons.
- On submit, posts survey fields plus an ordered list of question texts as `List<string>`.
- `DisplayOrder` is assigned from the list index.
- New surveys default to `IsActive = true`.

### `/Admin/Edit/{id}`

- If survey has zero responses: same dynamic form as Create, pre-populated. Full editing.
- If survey has responses: form rendered read-only with a message explaining why. Only activate/deactivate toggle remains functional.
- "Has responses" check: `context.Responses.Any(r => r.Question.SurveyFormId == id)`.

### Activate/Deactivate

- POST-only action. Toggles `SurveyForm.IsActive` and redirects back to admin list.
- No dedicated page — just a form button on the list and edit pages.

## Layout & Navigation

- Admin pages use `_AdminLayout.cshtml` extending the existing `_Layout.cshtml`. Adds admin nav with survey list link and logout button.
- Public layout unchanged. No "Admin" link in public nav — admins navigate directly to `/Admin`.

## Middleware & Service Registration

In `Program.cs`:

1. Add Identity services: `AddIdentity<IdentityUser, IdentityRole>().AddEntityFrameworkStores<SurveyDbContext>()`.
2. Configure login path to `/Admin/Login`.
3. Seed admin user after database migration (alongside existing seed data).

## Editing Rules

- Surveys with zero responses: fully editable (title, description, questions).
- Surveys with responses: locked. Read-only view with explanation. Can only be deactivated.
- Deactivated surveys remain in the database. No hard deletes.

## Testing Strategy

- **Admin PageModel tests** using existing `TestDbContext` pattern. Test CRUD operations and response-lock behavior.
- **Seed data tests** extended to verify admin user creation and idempotency.
- **Not tested**: JavaScript form behavior, Identity login/logout flow (standard library), Razor view rendering.
