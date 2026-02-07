using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Tests.Helpers;
using Survey.Web.Models;
using Survey.Web.Pages.Admin;

namespace Survey.Tests.Pages.Admin;

public class EditPageTests
{
    [Fact]
    public async Task OnGetAsync_LoadsSurveyWithPrePopulatedFields()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.Add(new SurveyForm
        {
            Title = "Test Survey",
            Description = "Desc",
            IsActive = true,
            Questions =
            [
                new Question { Text = "Q1", DisplayOrder = 1 },
                new Question { Text = "Q2", DisplayOrder = 2 }
            ]
        });
        context.SaveChanges();
        var id = context.SurveyForms.First().Id;

        var page = new EditModel(context);
        var result = await page.OnGetAsync(id);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Test Survey", page.Title);
        Assert.Equal("Desc", page.Description);
        Assert.Equal(2, page.Questions.Count);
        Assert.Equal("Q1", page.Questions[0]);
    }

    [Fact]
    public async Task OnGetAsync_InvalidId_ReturnsNotFound()
    {
        using var context = TestDbContext.Create();

        var page = new EditModel(context);
        var result = await page.OnGetAsync(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task OnGetAsync_SetsHasResponsesCorrectly()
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

        context.Responses.Add(new Response
        {
            QuestionId = survey.Questions[0].Id,
            AnswerText = "A1",
            SubmissionGroupId = Guid.NewGuid(),
            SubmittedAt = DateTime.UtcNow
        });
        context.SaveChanges();

        var page = new EditModel(context);
        await page.OnGetAsync(survey.Id);

        Assert.True(page.HasResponses);
    }

    [Fact]
    public async Task OnPostAsync_UpdatesSurvey()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.Add(new SurveyForm
        {
            Title = "Old Title",
            Description = "Old Desc",
            IsActive = true,
            Questions = [new Question { Text = "Old Q", DisplayOrder = 1 }]
        });
        context.SaveChanges();
        var id = context.SurveyForms.First().Id;

        var page = new EditModel(context)
        {
            Title = "New Title",
            Description = "New Desc",
            Questions = ["New Q1", "New Q2"]
        };

        var result = await page.OnPostAsync(id);

        Assert.IsType<RedirectToPageResult>(result);
        var survey = context.SurveyForms.Include(s => s.Questions).First();
        Assert.Equal("New Title", survey.Title);
        Assert.Equal("New Desc", survey.Description);
        Assert.Equal(2, survey.Questions.Count);
    }

    [Fact]
    public async Task OnPostAsync_ReplacesQuestionsEntirely()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.Add(new SurveyForm
        {
            Title = "Test",
            IsActive = true,
            Questions =
            [
                new Question { Text = "Old Q1", DisplayOrder = 1 },
                new Question { Text = "Old Q2", DisplayOrder = 2 }
            ]
        });
        context.SaveChanges();
        var id = context.SurveyForms.First().Id;

        var page = new EditModel(context)
        {
            Title = "Test",
            Questions = ["Brand New Q"]
        };

        await page.OnPostAsync(id);

        var questions = context.Questions.ToList();
        Assert.Single(questions);
        Assert.Equal("Brand New Q", questions[0].Text);
    }

    [Fact]
    public async Task OnPostAsync_BlockedWhenSurveyHasResponses()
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

        context.Responses.Add(new Response
        {
            QuestionId = survey.Questions[0].Id,
            AnswerText = "A1",
            SubmissionGroupId = Guid.NewGuid(),
            SubmittedAt = DateTime.UtcNow
        });
        context.SaveChanges();

        var page = new EditModel(context)
        {
            Title = "Hacked Title",
            Questions = ["Hacked Q"]
        };

        var result = await page.OnPostAsync(survey.Id);

        Assert.IsType<RedirectToPageResult>(result);
        // Original data should be unchanged
        var unchanged = context.SurveyForms.First();
        Assert.Equal("Test", unchanged.Title);
    }
}
