using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;
using Survey.Web.Models;

namespace Survey.Web.Pages.Admin;

public class EditModel(SurveyDbContext context) : PageModel
{
    [BindProperty]
    public string Title { get; set; } = string.Empty;

    [BindProperty]
    public string? Description { get; set; }

    [BindProperty]
    public List<string> Questions { get; set; } = [];

    public int SurveyId { get; set; }
    public bool HasResponses { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var survey = await context.SurveyForms
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (survey is null)
            return NotFound();

        SurveyId = id;
        Title = survey.Title;
        Description = survey.Description;
        Questions = survey.Questions.OrderBy(q => q.DisplayOrder).Select(q => q.Text).ToList();
        HasResponses = await context.Responses.AnyAsync(r => r.Question.SurveyFormId == id);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var survey = await context.SurveyForms
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (survey is null)
            return NotFound();

        SurveyId = id;
        HasResponses = await context.Responses.AnyAsync(r => r.Question.SurveyFormId == id);

        if (HasResponses)
            return RedirectToPage("/Admin/Edit", new { id });

        var filtered = Questions.Where(q => !string.IsNullOrWhiteSpace(q)).ToList();

        if (string.IsNullOrWhiteSpace(Title))
            ModelState.AddModelError(nameof(Title), "Title is required.");

        if (filtered.Count == 0)
            ModelState.AddModelError(nameof(Questions), "At least one question is required.");

        if (!ModelState.IsValid)
            return Page();

        survey.Title = Title.Trim();
        survey.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();

        context.Questions.RemoveRange(survey.Questions);
        survey.Questions = filtered.Select((text, i) => new Question
        {
            Text = text.Trim(),
            DisplayOrder = i + 1
        }).ToList();

        await context.SaveChangesAsync();

        return RedirectToPage("/Admin/Index");
    }
}
