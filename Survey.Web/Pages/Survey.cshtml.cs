using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;
using Survey.Web.Models;

namespace Survey.Web.Pages;

public class SurveyModel(SurveyDbContext context) : PageModel
{
    public SurveyForm? SurveyForm { get; set; }

    [BindProperty]
    public Dictionary<int, string> Answers { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        SurveyForm = await context.SurveyForms
            .Include(s => s.Questions.OrderBy(q => q.DisplayOrder))
            .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

        if (SurveyForm is null)
            return NotFound();

        SurveyForm.Questions = SurveyForm.Questions
            .OrderBy(q => q.DisplayOrder)
            .ToList();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var survey = await context.SurveyForms
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == id && s.IsActive);

        if (survey is null)
            return NotFound();

        var groupId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        foreach (var question in survey.Questions)
        {
            Answers.TryGetValue(question.Id, out var answerText);
            context.Responses.Add(new Response
            {
                QuestionId = question.Id,
                AnswerText = answerText ?? string.Empty,
                SubmittedAt = now,
                SubmissionGroupId = groupId
            });
        }

        await context.SaveChangesAsync();
        return RedirectToPage("/ThankYou");
    }
}
