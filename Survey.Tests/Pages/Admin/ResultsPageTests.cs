using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Survey.Tests.Helpers;
using Survey.Web.Data;
using Survey.Web.Models;
using Survey.Web.Pages.Admin;

namespace Survey.Tests.Pages.Admin;

public class ResultsPageTests
{
    [Fact]
    public async Task OnGetAsync_ValidId_LoadsSurveyAndResults()
    {
        using var context = TestDbContext.Create();
        var survey = CreateSurveyWithResponses(context);

        var page = new ResultsModel(context);
        var result = await page.OnGetAsync(survey.Id);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Test Survey", page.SurveyTitle);
    }

    [Fact]
    public async Task OnGetAsync_InvalidId_ReturnsNotFound()
    {
        using var context = TestDbContext.Create();
        var page = new ResultsModel(context);

        var result = await page.OnGetAsync(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task OnGetAsync_CountsUniqueSubmissions()
    {
        using var context = TestDbContext.Create();
        var survey = CreateSurveyWithResponses(context, submissionCount: 3);

        var page = new ResultsModel(context);
        await page.OnGetAsync(survey.Id);

        Assert.Equal(3, page.TotalSubmissions);
    }

    [Fact]
    public async Task OnGetAsync_NoResponses_ShowsZeroSubmissions()
    {
        using var context = TestDbContext.Create();
        var survey = new SurveyForm
        {
            Title = "Empty Survey",
            IsActive = true,
            Questions = [new Question { Text = "Q1", DisplayOrder = 1 }]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var page = new ResultsModel(context);
        await page.OnGetAsync(survey.Id);

        Assert.Equal(0, page.TotalSubmissions);
        Assert.Null(page.EarliestSubmission);
        Assert.Null(page.LatestSubmission);
        Assert.Empty(page.SubmissionsOverTime);
    }

    [Fact]
    public async Task OnGetAsync_QuestionsOrderedByDisplayOrder()
    {
        using var context = TestDbContext.Create();
        var survey = new SurveyForm
        {
            Title = "Order Test",
            IsActive = true,
            Questions =
            [
                new Question { Text = "Second", DisplayOrder = 2 },
                new Question { Text = "First", DisplayOrder = 1 },
                new Question { Text = "Third", DisplayOrder = 3 }
            ]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var page = new ResultsModel(context);
        await page.OnGetAsync(survey.Id);

        Assert.Equal("First", page.QuestionResults[0].QuestionText);
        Assert.Equal("Second", page.QuestionResults[1].QuestionText);
        Assert.Equal("Third", page.QuestionResults[2].QuestionText);
    }

    [Fact]
    public async Task OnGetAsync_ComputesDateRange()
    {
        using var context = TestDbContext.Create();
        var earliest = new DateTime(2025, 1, 10, 9, 0, 0);
        var latest = new DateTime(2025, 3, 15, 14, 30, 0);

        var survey = new SurveyForm
        {
            Title = "Date Range Test",
            IsActive = true,
            Questions = [new Question { Text = "Q1", DisplayOrder = 1 }]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var question = survey.Questions[0];
        context.Responses.AddRange(
            new Response { QuestionId = question.Id, AnswerText = "A1", SubmittedAt = earliest, SubmissionGroupId = Guid.NewGuid() },
            new Response { QuestionId = question.Id, AnswerText = "A2", SubmittedAt = new DateTime(2025, 2, 1), SubmissionGroupId = Guid.NewGuid() },
            new Response { QuestionId = question.Id, AnswerText = "A3", SubmittedAt = latest, SubmissionGroupId = Guid.NewGuid() }
        );
        context.SaveChanges();

        var page = new ResultsModel(context);
        await page.OnGetAsync(survey.Id);

        Assert.Equal(earliest, page.EarliestSubmission);
        Assert.Equal(latest, page.LatestSubmission);
    }

    [Fact]
    public async Task OnGetAsync_SubmissionsOverTime_GroupsByDate()
    {
        using var context = TestDbContext.Create();
        var survey = new SurveyForm
        {
            Title = "Chart Test",
            IsActive = true,
            Questions = [new Question { Text = "Q1", DisplayOrder = 1 }]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var question = survey.Questions[0];
        var day1 = new DateTime(2025, 6, 1, 10, 0, 0);
        var day2 = new DateTime(2025, 6, 2, 14, 0, 0);

        // 2 submissions on day 1, 1 on day 2
        context.Responses.AddRange(
            new Response { QuestionId = question.Id, AnswerText = "A1", SubmittedAt = day1, SubmissionGroupId = Guid.NewGuid() },
            new Response { QuestionId = question.Id, AnswerText = "A2", SubmittedAt = day1.AddHours(2), SubmissionGroupId = Guid.NewGuid() },
            new Response { QuestionId = question.Id, AnswerText = "A3", SubmittedAt = day2, SubmissionGroupId = Guid.NewGuid() }
        );
        context.SaveChanges();

        var page = new ResultsModel(context);
        await page.OnGetAsync(survey.Id);

        Assert.Equal(2, page.SubmissionsOverTime.Count);
        Assert.Equal("2025-06-01", page.SubmissionsOverTime[0].Date);
        Assert.Equal(2, page.SubmissionsOverTime[0].Count);
        Assert.Equal("2025-06-02", page.SubmissionsOverTime[1].Date);
        Assert.Equal(1, page.SubmissionsOverTime[1].Count);
    }

    [Fact]
    public async Task OnGetAsync_ResponsesOrderedBySubmissionTime()
    {
        using var context = TestDbContext.Create();
        var survey = new SurveyForm
        {
            Title = "Order Test",
            IsActive = true,
            Questions = [new Question { Text = "Q1", DisplayOrder = 1 }]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var question = survey.Questions[0];
        var t1 = new DateTime(2025, 1, 1, 10, 0, 0);
        var t2 = new DateTime(2025, 1, 1, 8, 0, 0);  // earlier
        var t3 = new DateTime(2025, 1, 1, 12, 0, 0);

        context.Responses.AddRange(
            new Response { QuestionId = question.Id, AnswerText = "Later", SubmittedAt = t1, SubmissionGroupId = Guid.NewGuid() },
            new Response { QuestionId = question.Id, AnswerText = "Earliest", SubmittedAt = t2, SubmissionGroupId = Guid.NewGuid() },
            new Response { QuestionId = question.Id, AnswerText = "Latest", SubmittedAt = t3, SubmissionGroupId = Guid.NewGuid() }
        );
        context.SaveChanges();

        var page = new ResultsModel(context);
        await page.OnGetAsync(survey.Id);

        var responses = page.QuestionResults[0].Responses;
        Assert.Equal("Earliest", responses[0].AnswerText);
        Assert.Equal("Later", responses[1].AnswerText);
        Assert.Equal("Latest", responses[2].AnswerText);
    }

    [Fact]
    public async Task OnGetAsync_InactiveSurvey_StillShowsResults()
    {
        using var context = TestDbContext.Create();
        var survey = new SurveyForm
        {
            Title = "Closed Survey",
            IsActive = false,
            Questions = [new Question { Text = "Q1", DisplayOrder = 1 }]
        };
        context.SurveyForms.Add(survey);
        context.SaveChanges();

        var question = survey.Questions[0];
        context.Responses.Add(new Response
        {
            QuestionId = question.Id,
            AnswerText = "Answer",
            SubmittedAt = DateTime.UtcNow,
            SubmissionGroupId = Guid.NewGuid()
        });
        context.SaveChanges();

        var page = new ResultsModel(context);
        var result = await page.OnGetAsync(survey.Id);

        Assert.IsType<PageResult>(result);
        Assert.Equal(1, page.TotalSubmissions);
    }

    private static SurveyForm CreateSurveyWithResponses(SurveyDbContext context, int submissionCount = 2)
    {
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

        for (var i = 0; i < submissionCount; i++)
        {
            var groupId = Guid.NewGuid();
            var submittedAt = DateTime.UtcNow.AddDays(-submissionCount + i);
            foreach (var question in survey.Questions)
            {
                context.Responses.Add(new Response
                {
                    QuestionId = question.Id,
                    AnswerText = $"Answer {i + 1} for {question.Text}",
                    SubmittedAt = submittedAt,
                    SubmissionGroupId = groupId
                });
            }
        }
        context.SaveChanges();

        return survey;
    }
}
