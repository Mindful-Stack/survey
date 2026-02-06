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
