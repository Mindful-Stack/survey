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
