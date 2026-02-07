using Survey.Tests.Helpers;
using Survey.Web.Models;
using Survey.Web.Pages.Admin;

namespace Survey.Tests.Pages.Admin;

public class AdminIndexPageTests
{
    [Fact]
    public async Task OnGetAsync_ReturnsAllSurveys_ActiveAndInactive()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.AddRange(
            new SurveyForm { Title = "Active", IsActive = true },
            new SurveyForm { Title = "Inactive", IsActive = false }
        );
        context.SaveChanges();

        var page = new AdminIndexModel(context);
        await page.OnGetAsync();

        Assert.Equal(2, page.Surveys.Count);
    }

    [Fact]
    public async Task OnGetAsync_CalculatesQuestionCount()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.Add(new SurveyForm
        {
            Title = "Test",
            IsActive = true,
            Questions =
            [
                new Question { Text = "Q1", DisplayOrder = 1 },
                new Question { Text = "Q2", DisplayOrder = 2 }
            ]
        });
        context.SaveChanges();

        var page = new AdminIndexModel(context);
        await page.OnGetAsync();

        Assert.Equal(2, page.Surveys[0].QuestionCount);
    }

    [Fact]
    public async Task OnGetAsync_CalculatesResponseCount()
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

        var groupId1 = Guid.NewGuid();
        var groupId2 = Guid.NewGuid();
        context.Responses.AddRange(
            new Response { QuestionId = survey.Questions[0].Id, AnswerText = "A1", SubmissionGroupId = groupId1, SubmittedAt = DateTime.UtcNow },
            new Response { QuestionId = survey.Questions[0].Id, AnswerText = "A2", SubmissionGroupId = groupId2, SubmittedAt = DateTime.UtcNow }
        );
        context.SaveChanges();

        var page = new AdminIndexModel(context);
        await page.OnGetAsync();

        Assert.Equal(2, page.Surveys[0].ResponseCount);
    }

    [Fact]
    public async Task OnGetAsync_DetectsHasResponses()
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

        var page = new AdminIndexModel(context);
        await page.OnGetAsync();

        Assert.True(page.Surveys[0].HasResponses);
    }

    [Fact]
    public async Task OnGetAsync_EmptyDatabase_ReturnsEmptyList()
    {
        using var context = TestDbContext.Create();

        var page = new AdminIndexModel(context);
        await page.OnGetAsync();

        Assert.Empty(page.Surveys);
    }
}
