# Survey App Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Build an anonymous survey application where users fill in text-based surveys that are stored in SQL Server.

**Architecture:** ASP.NET Core Razor Pages with EF Core. Three entities (Survey, Question, Response). PageModels talk directly to DbContext. Tests use EF Core's in-memory SQLite provider for fast isolated testing.

**Tech Stack:** .NET 10.0, ASP.NET Core Razor Pages, EF Core (SqlServer for prod, SQLite for tests), xUnit, Bootstrap 5

---

### Task 1: Create Test Project and Install NuGet Packages

**Files:**
- Create: `Survey.Tests/Survey.Tests.csproj`
- Modify: `Survey.Web/Survey.Web.csproj`
- Modify: `Survey.slnx`

**Step 1: Add NuGet packages to Survey.Web**

Run:
```bash
cd Survey.Web && dotnet add package Microsoft.EntityFrameworkCore.SqlServer && dotnet add package Microsoft.EntityFrameworkCore.Tools
```

**Step 2: Create the test project**

Run:
```bash
cd C:\Users\danie\Source\Survey && dotnet new xunit -n Survey.Tests -f net10.0
```

**Step 3: Add test project dependencies**

Run:
```bash
cd Survey.Tests && dotnet add reference ../Survey.Web/Survey.Web.csproj && dotnet add package Microsoft.EntityFrameworkCore.Sqlite
```

**Step 4: Add test project to solution**

Run:
```bash
cd C:\Users\danie\Source\Survey && dotnet sln Survey.slnx add Survey.Tests/Survey.Tests.csproj
```

**Step 5: Delete the auto-generated UnitTest1.cs**

Delete: `Survey.Tests/UnitTest1.cs`

**Step 6: Verify everything builds**

Run: `dotnet build`
Expected: Build succeeded with 0 errors.

**Step 7: Commit**

```bash
git add -A && git commit -m "chore: add EF Core packages and xUnit test project"
```

---

### Task 2: Entity Models

**Files:**
- Create: `Survey.Web/Models/Survey.cs`
- Create: `Survey.Web/Models/Question.cs`
- Create: `Survey.Web/Models/Response.cs`
- Create: `Survey.Tests/Models/SurveyEntityTests.cs`

**Step 1: Write failing tests for entity relationships**

Create `Survey.Tests/Models/SurveyEntityTests.cs`:

```csharp
using Survey.Web.Models;

namespace Survey.Tests.Models;

public class SurveyEntityTests
{
    [Fact]
    public void Survey_Questions_InitializedAsEmptyList()
    {
        var survey = new SurveyForm();
        Assert.NotNull(survey.Questions);
        Assert.Empty(survey.Questions);
    }

    [Fact]
    public void Question_Responses_InitializedAsEmptyList()
    {
        var question = new Question();
        Assert.NotNull(question.Responses);
        Assert.Empty(question.Responses);
    }

    [Fact]
    public void Response_HasSubmissionGroupId()
    {
        var response = new Response();
        Assert.Equal(Guid.Empty, response.SubmissionGroupId);
    }
}
```

Note: We name the entity `SurveyForm` to avoid collision with the `Survey.Web` namespace.

**Step 2: Run tests to verify they fail**

Run: `dotnet test Survey.Tests --filter "SurveyEntityTests" --verbosity normal`
Expected: FAIL — types do not exist yet.

**Step 3: Create Survey.Web/Models/Survey.cs**

```csharp
namespace Survey.Web.Models;

public class SurveyForm
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public List<Question> Questions { get; set; } = [];
}
```

**Step 4: Create Survey.Web/Models/Question.cs**

```csharp
namespace Survey.Web.Models;

public class Question
{
    public int Id { get; set; }
    public int SurveyFormId { get; set; }
    public SurveyForm SurveyForm { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public List<Response> Responses { get; set; } = [];
}
```

**Step 5: Create Survey.Web/Models/Response.cs**

```csharp
namespace Survey.Web.Models;

public class Response
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public string AnswerText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public Guid SubmissionGroupId { get; set; }
}
```

**Step 6: Run tests to verify they pass**

Run: `dotnet test Survey.Tests --filter "SurveyEntityTests" --verbosity normal`
Expected: 3 passed.

**Step 7: Commit**

```bash
git add -A && git commit -m "feat: add Survey, Question, and Response entity models"
```

---

### Task 3: DbContext and Test Helper

**Files:**
- Create: `Survey.Web/Data/SurveyDbContext.cs`
- Create: `Survey.Tests/Helpers/TestDbContext.cs`
- Create: `Survey.Tests/Data/SurveyDbContextTests.cs`

**Step 1: Write failing test for DbContext**

Create `Survey.Tests/Helpers/TestDbContext.cs` (shared test helper):

```csharp
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;

namespace Survey.Tests.Helpers;

public static class TestDbContext
{
    public static SurveyDbContext Create()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<SurveyDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new SurveyDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
```

Create `Survey.Tests/Data/SurveyDbContextTests.cs`:

```csharp
using Survey.Tests.Helpers;
using Survey.Web.Models;

namespace Survey.Tests.Data;

public class SurveyDbContextTests
{
    [Fact]
    public void CanInsertAndRetrieveSurveyWithQuestions()
    {
        using var context = TestDbContext.Create();

        var survey = new SurveyForm
        {
            Title = "Test Survey",
            IsActive = true,
            Questions =
            [
                new Question { Text = "Q1", DisplayOrder = 1 },
                new Question { Text = "Q2", DisplayOrder = 2 }
            ]
        };

        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var loaded = context.SurveyForms
            .First(s => s.Title == "Test Survey");
        Assert.Equal(2, loaded.Questions.Count);
    }

    [Fact]
    public void CanInsertAndRetrieveResponses()
    {
        using var context = TestDbContext.Create();

        var survey = new SurveyForm
        {
            Title = "Test",
            IsActive = true,
            Questions = [new Question { Text = "Q1", DisplayOrder = 1 }]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var groupId = Guid.NewGuid();
        context.Responses.Add(new Response
        {
            QuestionId = survey.Questions[0].Id,
            AnswerText = "My answer",
            SubmittedAt = DateTime.UtcNow,
            SubmissionGroupId = groupId
        });
        context.SaveChanges();

        var responses = context.Responses
            .Where(r => r.SubmissionGroupId == groupId)
            .ToList();
        Assert.Single(responses);
        Assert.Equal("My answer", responses[0].AnswerText);
    }
}
```

**Step 2: Run tests to verify they fail**

Run: `dotnet test Survey.Tests --filter "SurveyDbContextTests" --verbosity normal`
Expected: FAIL — `SurveyDbContext` does not exist.

**Step 3: Create Survey.Web/Data/SurveyDbContext.cs**

```csharp
using Microsoft.EntityFrameworkCore;
using Survey.Web.Models;

namespace Survey.Web.Data;

public class SurveyDbContext(DbContextOptions<SurveyDbContext> options) : DbContext(options)
{
    public DbSet<SurveyForm> SurveyForms => Set<SurveyForm>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Response> Responses => Set<Response>();
}
```

**Step 4: Run tests to verify they pass**

Run: `dotnet test Survey.Tests --filter "SurveyDbContextTests" --verbosity normal`
Expected: 2 passed.

**Step 5: Commit**

```bash
git add -A && git commit -m "feat: add SurveyDbContext with SQLite test helper"
```

---

### Task 4: Seed Data

**Files:**
- Create: `Survey.Web/Data/SeedData.cs`
- Create: `Survey.Tests/Data/SeedDataTests.cs`

**Step 1: Write failing tests for seed data**

Create `Survey.Tests/Data/SeedDataTests.cs`:

```csharp
using Survey.Tests.Helpers;
using Survey.Web.Data;

namespace Survey.Tests.Data;

public class SeedDataTests
{
    [Fact]
    public void Initialize_EmptyDatabase_CreatesSampleSurvey()
    {
        using var context = TestDbContext.Create();

        SeedData.Initialize(context);

        Assert.Single(context.SurveyForms);
        var survey = context.SurveyForms.First();
        Assert.True(survey.IsActive);
        Assert.True(survey.Questions.Count >= 3);
    }

    [Fact]
    public void Initialize_ExistingData_DoesNotDuplicate()
    {
        using var context = TestDbContext.Create();

        SeedData.Initialize(context);
        SeedData.Initialize(context);

        Assert.Single(context.SurveyForms);
    }
}
```

**Step 2: Run tests to verify they fail**

Run: `dotnet test Survey.Tests --filter "SeedDataTests" --verbosity normal`
Expected: FAIL — `SeedData` does not exist.

**Step 3: Create Survey.Web/Data/SeedData.cs**

```csharp
using Survey.Web.Models;

namespace Survey.Web.Data;

public static class SeedData
{
    public static void Initialize(SurveyDbContext context)
    {
        if (context.SurveyForms.Any())
            return;

        context.SurveyForms.Add(new SurveyForm
        {
            Title = "Customer Feedback Survey",
            Description = "Help us improve our service by answering a few questions.",
            IsActive = true,
            Questions =
            [
                new Question { Text = "What do you like most about our service?", DisplayOrder = 1 },
                new Question { Text = "What could we improve?", DisplayOrder = 2 },
                new Question { Text = "Any additional comments?", DisplayOrder = 3 }
            ]
        });

        context.SaveChanges();
    }
}
```

**Step 4: Run tests to verify they pass**

Run: `dotnet test Survey.Tests --filter "SeedDataTests" --verbosity normal`
Expected: 2 passed.

**Step 5: Commit**

```bash
git add -A && git commit -m "feat: add seed data for sample survey"
```

---

### Task 5: Wire Up DbContext and Seed Data in Program.cs

**Files:**
- Modify: `Survey.Web/Program.cs`
- Modify: `Survey.Web/appsettings.json`

**Step 1: Add connection string to appsettings.json**

Add to `Survey.Web/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "SurveyDb": "Server=(localdb)\\mssqllocaldb;Database=SurveyDb;Trusted_Connection=true;TrustServerCertificate=true"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

**Step 2: Register DbContext and seed data in Program.cs**

Replace `Survey.Web/Program.cs` with:

```csharp
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddDbContext<SurveyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SurveyDb")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SurveyDbContext>();
    context.Database.Migrate();
    SeedData.Initialize(context);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
```

**Step 3: Create the initial EF Core migration**

Run:
```bash
cd Survey.Web && dotnet ef migrations add InitialCreate
```

Expected: Migration files created in `Survey.Web/Migrations/`.

**Step 4: Verify build**

Run: `dotnet build`
Expected: Build succeeded.

**Step 5: Commit**

```bash
git add -A && git commit -m "feat: wire up EF Core DbContext, migrations, and seed data in Program.cs"
```

---

### Task 6: Index Page — List Active Surveys

**Files:**
- Modify: `Survey.Web/Pages/Index.cshtml.cs`
- Modify: `Survey.Web/Pages/Index.cshtml`
- Create: `Survey.Tests/Pages/IndexPageTests.cs`

**Step 1: Write failing tests for Index page**

Create `Survey.Tests/Pages/IndexPageTests.cs`:

```csharp
using Survey.Tests.Helpers;
using Survey.Web.Models;
using Survey.Web.Pages;

namespace Survey.Tests.Pages;

public class IndexPageTests
{
    [Fact]
    public async Task OnGetAsync_ReturnsOnlyActiveSurveys()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.AddRange(
            new SurveyForm { Title = "Active", IsActive = true },
            new SurveyForm { Title = "Inactive", IsActive = false }
        );
        context.SaveChanges();

        var page = new IndexModel(context);
        await page.OnGetAsync();

        Assert.Single(page.Surveys);
        Assert.Equal("Active", page.Surveys[0].Title);
    }

    [Fact]
    public async Task OnGetAsync_EmptyDatabase_ReturnsEmptyList()
    {
        using var context = TestDbContext.Create();

        var page = new IndexModel(context);
        await page.OnGetAsync();

        Assert.Empty(page.Surveys);
    }
}
```

**Step 2: Run tests to verify they fail**

Run: `dotnet test Survey.Tests --filter "IndexPageTests" --verbosity normal`
Expected: FAIL — `IndexModel` constructor doesn't accept `SurveyDbContext`, no `Surveys` property, no `OnGetAsync`.

**Step 3: Update Survey.Web/Pages/Index.cshtml.cs**

```csharp
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;
using Survey.Web.Models;

namespace Survey.Web.Pages;

public class IndexModel(SurveyDbContext context) : PageModel
{
    public List<SurveyForm> Surveys { get; set; } = [];

    public async Task OnGetAsync()
    {
        Surveys = await context.SurveyForms
            .Where(s => s.IsActive)
            .ToListAsync();
    }
}
```

**Step 4: Run tests to verify they pass**

Run: `dotnet test Survey.Tests --filter "IndexPageTests" --verbosity normal`
Expected: 2 passed.

**Step 5: Update Survey.Web/Pages/Index.cshtml**

```html
@page
@model IndexModel
@{
    ViewData["Title"] = "Surveys";
}

<h1>Available Surveys</h1>

@if (Model.Surveys.Count == 0)
{
    <p>No surveys available at this time.</p>
}
else
{
    <div class="list-group">
        @foreach (var survey in Model.Surveys)
        {
            <a asp-page="/Survey" asp-route-id="@survey.Id" class="list-group-item list-group-item-action">
                <h5 class="mb-1">@survey.Title</h5>
                @if (survey.Description is not null)
                {
                    <p class="mb-0 text-muted">@survey.Description</p>
                }
            </a>
        }
    </div>
}
```

**Step 6: Verify build**

Run: `dotnet build`
Expected: Build succeeded.

**Step 7: Commit**

```bash
git add -A && git commit -m "feat: Index page lists active surveys"
```

---

### Task 7: Survey Page — Display Form and Handle Submission

**Files:**
- Create: `Survey.Web/Pages/Survey.cshtml.cs`
- Create: `Survey.Web/Pages/Survey.cshtml`
- Create: `Survey.Tests/Pages/SurveyPageTests.cs`

**Step 1: Write failing tests for Survey page**

Create `Survey.Tests/Pages/SurveyPageTests.cs`:

```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Survey.Tests.Helpers;
using Survey.Web.Models;
using Survey.Web.Pages;

namespace Survey.Tests.Pages;

public class SurveyPageTests
{
    [Fact]
    public async Task OnGetAsync_ValidId_LoadsSurveyWithQuestions()
    {
        using var context = TestDbContext.Create();
        var survey = new SurveyForm
        {
            Title = "Test",
            IsActive = true,
            Questions =
            [
                new Question { Text = "Q1", DisplayOrder = 2 },
                new Question { Text = "Q2", DisplayOrder = 1 }
            ]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var page = new SurveyModel(context);
        var result = await page.OnGetAsync(survey.Id);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Test", page.SurveyForm!.Title);
        Assert.Equal(2, page.SurveyForm.Questions.Count);
        Assert.Equal("Q2", page.SurveyForm.Questions[0].Text); // ordered by DisplayOrder
    }

    [Fact]
    public async Task OnGetAsync_InvalidId_ReturnsNotFound()
    {
        using var context = TestDbContext.Create();
        var page = new SurveyModel(context);

        var result = await page.OnGetAsync(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task OnGetAsync_InactiveSurvey_ReturnsNotFound()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.Add(new SurveyForm { Title = "Inactive", IsActive = false });
        context.SaveChanges();

        var page = new SurveyModel(context);
        var result = await page.OnGetAsync(1);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task OnPostAsync_ValidSubmission_SavesResponsesAndRedirects()
    {
        using var context = TestDbContext.Create();
        var survey = new SurveyForm
        {
            Title = "Test",
            IsActive = true,
            Questions =
            [
                new Question { Text = "Q1", DisplayOrder = 1 },
                new Question { Text = "Q2", DisplayOrder = 2 }
            ]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var page = new SurveyModel(context);
        page.Answers = new Dictionary<int, string>
        {
            { survey.Questions[0].Id, "Answer 1" },
            { survey.Questions[1].Id, "Answer 2" }
        };

        var result = await page.OnPostAsync(survey.Id);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/ThankYou", redirect.PageName);

        var responses = context.Responses.ToList();
        Assert.Equal(2, responses.Count);
        Assert.All(responses, r => Assert.NotEqual(Guid.Empty, r.SubmissionGroupId));
        Assert.Equal(responses[0].SubmissionGroupId, responses[1].SubmissionGroupId);
    }

    [Fact]
    public async Task OnPostAsync_InvalidSurveyId_ReturnsNotFound()
    {
        using var context = TestDbContext.Create();
        var page = new SurveyModel(context);
        page.Answers = new Dictionary<int, string>();

        var result = await page.OnPostAsync(999);

        Assert.IsType<NotFoundResult>(result);
    }
}
```

**Step 2: Run tests to verify they fail**

Run: `dotnet test Survey.Tests --filter "SurveyPageTests" --verbosity normal`
Expected: FAIL — `SurveyModel` does not exist.

**Step 3: Create Survey.Web/Pages/Survey.cshtml.cs**

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;
using Survey.Web.Models;

namespace Survey.Web.Pages;

public class SurveyModel(SurveyDbContext context) : PageModel
{
    public SurveyForm? SurveyForm { get; set; }

    [BindProperty]
    public Dictionary<int, string> Answers { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        SurveyForm = await context.SurveyForms
            .Include(s => s.Questions.OrderBy(q => q.DisplayOrder))
            .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

        if (SurveyForm is null)
            return NotFound();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var survey = await context.SurveyForms
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

        if (survey is null)
            return NotFound();

        var groupId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        foreach (var question in survey.Questions)
        {
            Answers.TryGetValue(question.Id, out var answerText);
            context.Responses.Add(new Response
            {
                QuestionId = question.Id,
                AnswerText = answerText ?? string.Empty,
                SubmittedAt = now,
                SubmissionGroupId = groupId
            });
        }

        await context.SaveChangesAsync();
        return RedirectToPage("/ThankYou");
    }
}
```

**Step 4: Run tests to verify they pass**

Run: `dotnet test Survey.Tests --filter "SurveyPageTests" --verbosity normal`
Expected: 5 passed.

**Step 5: Create Survey.Web/Pages/Survey.cshtml**

```html
@page "{id:int}"
@model SurveyModel
@{
    ViewData["Title"] = Model.SurveyForm!.Title;
}

<h1>@Model.SurveyForm.Title</h1>

@if (Model.SurveyForm.Description is not null)
{
    <p class="lead">@Model.SurveyForm.Description</p>
}

<form method="post">
    @foreach (var question in Model.SurveyForm.Questions)
    {
        <div class="mb-3">
            <label class="form-label fw-bold">@question.Text</label>
            <textarea name="Answers[@question.Id]"
                      class="form-control"
                      rows="3"
                      required></textarea>
        </div>
    }
    <button type="submit" class="btn btn-primary">Submit</button>
</form>

@section Scripts {
    <partial name="_ValidationScriptsPartial" />
}
```

**Step 6: Verify build**

Run: `dotnet build`
Expected: Build succeeded.

**Step 7: Commit**

```bash
git add -A && git commit -m "feat: Survey page displays form and saves responses"
```

---

### Task 8: ThankYou Page

**Files:**
- Create: `Survey.Web/Pages/ThankYou.cshtml.cs`
- Create: `Survey.Web/Pages/ThankYou.cshtml`

This is a static page with no logic — no test needed.

**Step 1: Create Survey.Web/Pages/ThankYou.cshtml.cs**

```csharp
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Survey.Web.Pages;

public class ThankYouModel : PageModel
{
}
```

**Step 2: Create Survey.Web/Pages/ThankYou.cshtml**

```html
@page
@model ThankYouModel
@{
    ViewData["Title"] = "Thank You";
}

<div class="text-center">
    <h1>Thank you!</h1>
    <p class="lead">Your responses have been submitted.</p>
    <a asp-page="/Index" class="btn btn-primary mt-3">Back to surveys</a>
</div>
```

**Step 3: Verify build**

Run: `dotnet build`
Expected: Build succeeded.

**Step 4: Commit**

```bash
git add -A && git commit -m "feat: add ThankYou confirmation page"
```

---

### Task 9: Run All Tests and Final Verification

**Step 1: Run all tests**

Run: `dotnet test --verbosity normal`
Expected: All tests pass (11 total: 3 entity, 2 dbcontext, 2 seed, 2 index, 5 survey page = ~14 tests, some are from earlier estimates — exact count may vary but 0 failures).

**Step 2: Run the application and verify manually**

Run: `dotnet run --project Survey.Web`
Expected: App starts, browse to `https://localhost:7139`. Index page shows "Customer Feedback Survey". Click it, fill in textareas, submit, see ThankYou page.

**Step 3: Commit any final fixes if needed**

---

### Task 10: Update CLAUDE.md

**Files:**
- Modify: `CLAUDE.md`

**Step 1: Update CLAUDE.md with new project info**

Add the following sections to reflect the current state:

- Test command: `dotnet test` (runs all tests), `dotnet test --filter "ClassName"` (runs single test class)
- Document the entity naming: `SurveyForm` (not `Survey`) to avoid namespace collision
- Document the test helper: `Survey.Tests/Helpers/TestDbContext.cs` creates in-memory SQLite contexts
- Document the EF Core migration command: `cd Survey.Web && dotnet ef migrations add <Name>`

**Step 2: Commit**

```bash
git add -A && git commit -m "docs: update CLAUDE.md with testing and EF Core info"
```
