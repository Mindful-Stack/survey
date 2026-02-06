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
