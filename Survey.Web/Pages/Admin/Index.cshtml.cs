using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;

namespace Survey.Web.Pages.Admin;

public class AdminIndexModel(SurveyDbContext context) : PageModel
{
    public List<SurveyListItem> Surveys { get; set; } = [];

    public async Task OnGetAsync()
    {
        Surveys = await context.SurveyForms
            .Select(s => new SurveyListItem
            {
                Id = s.Id,
                Title = s.Title,
                IsActive = s.IsActive,
                QuestionCount = s.Questions.Count,
                ResponseCount = s.Questions.SelectMany(q => q.Responses)
                    .Select(r => r.SubmissionGroupId).Distinct().Count(),
                HasResponses = s.Questions.SelectMany(q => q.Responses).Any()
            })
            .ToListAsync();
    }
}

public record SurveyListItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public int QuestionCount { get; init; }
    public int ResponseCount { get; init; }
    public bool HasResponses { get; init; }
}
