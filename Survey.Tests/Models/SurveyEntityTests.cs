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
