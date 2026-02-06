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
