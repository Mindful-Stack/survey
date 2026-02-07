using Microsoft.AspNetCore.Mvc;
using Survey.Tests.Helpers;
using Survey.Web.Models;
using Survey.Web.Pages.Admin;

namespace Survey.Tests.Pages.Admin;

public class ToggleActivePageTests
{
    [Fact]
    public async Task OnPostAsync_TogglesActiveToInactive()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.Add(new SurveyForm { Title = "Test", IsActive = true });
        context.SaveChanges();
        var id = context.SurveyForms.First().Id;

        var page = new ToggleActiveModel(context);
        var result = await page.OnPostAsync(id);

        Assert.IsType<RedirectToPageResult>(result);
        Assert.False(context.SurveyForms.First().IsActive);
    }

    [Fact]
    public async Task OnPostAsync_TogglesInactiveToActive()
    {
        using var context = TestDbContext.Create();
        context.SurveyForms.Add(new SurveyForm { Title = "Test", IsActive = false });
        context.SaveChanges();
        var id = context.SurveyForms.First().Id;

        var page = new ToggleActiveModel(context);
        await page.OnPostAsync(id);

        Assert.True(context.SurveyForms.First().IsActive);
    }

    [Fact]
    public async Task OnPostAsync_InvalidId_ReturnsNotFound()
    {
        using var context = TestDbContext.Create();

        var page = new ToggleActiveModel(context);
        var result = await page.OnPostAsync(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void OnGet_RedirectsToIndex()
    {
        using var context = TestDbContext.Create();

        var page = new ToggleActiveModel(context);
        var result = page.OnGet();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Admin/Index", redirect.PageName);
    }
}
