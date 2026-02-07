using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Survey.Tests.Helpers;
using Survey.Web.Pages.Admin;

namespace Survey.Tests.Pages.Admin;

public class CreatePageTests
{
    [Fact]
    public async Task OnPostAsync_ValidData_CreatesSurveyWithCorrectDisplayOrder()
    {
        using var context = TestDbContext.Create();
        var page = new CreateModel(context)
        {
            Title = "New Survey",
            Description = "A description",
            Questions = ["First question", "Second question", "Third question"]
        };

        var result = await page.OnPostAsync();

        Assert.IsType<RedirectToPageResult>(result);
        var survey = context.SurveyForms.First();
        Assert.Equal("New Survey", survey.Title);
        Assert.True(survey.IsActive);

        var questions = context.Questions.OrderBy(q => q.DisplayOrder).ToList();
        Assert.Equal(3, questions.Count);
        Assert.Equal(1, questions[0].DisplayOrder);
        Assert.Equal(2, questions[1].DisplayOrder);
        Assert.Equal(3, questions[2].DisplayOrder);
    }

    [Fact]
    public async Task OnPostAsync_EmptyTitle_ReturnsPageWithError()
    {
        using var context = TestDbContext.Create();
        var page = new CreateModel(context)
        {
            Title = "",
            Questions = ["Q1"]
        };

        var result = await page.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.False(page.ModelState.IsValid);
        Assert.True(page.ModelState.ContainsKey("Title"));
    }

    [Fact]
    public async Task OnPostAsync_NoQuestions_ReturnsPageWithError()
    {
        using var context = TestDbContext.Create();
        var page = new CreateModel(context)
        {
            Title = "Test",
            Questions = []
        };

        var result = await page.OnPostAsync();

        Assert.IsType<PageResult>(result);
        Assert.True(page.ModelState.ContainsKey("Questions"));
    }

    [Fact]
    public async Task OnPostAsync_FiltersEmptyQuestionStrings()
    {
        using var context = TestDbContext.Create();
        var page = new CreateModel(context)
        {
            Title = "Test",
            Questions = ["Q1", "", "  ", "Q2"]
        };

        var result = await page.OnPostAsync();

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(2, context.Questions.Count());
    }

    [Fact]
    public async Task OnPostAsync_NewSurvey_DefaultsToActive()
    {
        using var context = TestDbContext.Create();
        var page = new CreateModel(context)
        {
            Title = "Test",
            Questions = ["Q1"]
        };

        await page.OnPostAsync();

        Assert.True(context.SurveyForms.First().IsActive);
    }
}
