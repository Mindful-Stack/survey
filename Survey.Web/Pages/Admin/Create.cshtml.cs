using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Survey.Web.Data;
using Survey.Web.Models;

namespace Survey.Web.Pages.Admin;

public class CreateModel(SurveyDbContext context) : PageModel
{
    [BindProperty]
    public string Title { get; set; } = string.Empty;

    [BindProperty]
    public string? Description { get; set; }

    [BindProperty]
    public List<string> Questions { get; set; } = [];

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        var filtered = Questions.Where(q => !string.IsNullOrWhiteSpace(q)).ToList();

        if (string.IsNullOrWhiteSpace(Title))
            ModelState.AddModelError(nameof(Title), "Title is required.");

        if (filtered.Count == 0)
            ModelState.AddModelError(nameof(Questions), "At least one question is required.");

        if (!ModelState.IsValid)
            return Page();

        var survey = new SurveyForm
        {
            Title = Title.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            IsActive = true,
            Questions = filtered.Select((text, i) => new Question
            {
                Text = text.Trim(),
                DisplayOrder = i + 1
            }).ToList()
        };

        context.SurveyForms.Add(survey);
        await context.SaveChangesAsync();

        return RedirectToPage("/Admin/Index");
    }
}
