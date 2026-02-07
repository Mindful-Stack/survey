using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;

namespace Survey.Web.Pages.Admin;

public class ResultsModel(SurveyDbContext context) : PageModel
{
    public string SurveyTitle { get; set; } = string.Empty;
    public string? SurveyDescription { get; set; }
    public int TotalSubmissions { get; set; }
    public DateTime? EarliestSubmission { get; set; }
    public DateTime? LatestSubmission { get; set; }
    public List<QuestionResult> QuestionResults { get; set; } = [];
    public List<ChartDataPoint> SubmissionsOverTime { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var survey = await context.SurveyForms
            .Include(s => s.Questions)
                .ThenInclude(q => q.Responses)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (survey is null)
            return NotFound();

        SurveyTitle = survey.Title;
        SurveyDescription = survey.Description;

        // Re-sort questions in memory (SQLite in-memory provider doesn't reliably order in Include)
        var questions = survey.Questions.OrderBy(q => q.DisplayOrder).ToList();

        var allResponses = questions.SelectMany(q => q.Responses).ToList();
        var submissionIds = allResponses.Select(r => r.SubmissionGroupId).Distinct().ToList();

        TotalSubmissions = submissionIds.Count;

        if (allResponses.Count > 0)
        {
            EarliestSubmission = allResponses.Min(r => r.SubmittedAt);
            LatestSubmission = allResponses.Max(r => r.SubmittedAt);
        }

        QuestionResults = questions.Select(q => new QuestionResult
        {
            QuestionText = q.Text,
            Responses = q.Responses
                .OrderBy(r => r.SubmittedAt)
                .Select(r => new ResponseEntry
                {
                    AnswerText = r.AnswerText,
                    SubmittedAt = r.SubmittedAt
                })
                .ToList()
        }).ToList();

        SubmissionsOverTime = allResponses
            .GroupBy(r => r.SubmissionGroupId)
            .Select(g => g.Min(r => r.SubmittedAt))
            .GroupBy(dt => dt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new ChartDataPoint
            {
                Date = g.Key.ToString("yyyy-MM-dd"),
                Count = g.Count()
            })
            .ToList();

        return Page();
    }
}

public record QuestionResult
{
    public string QuestionText { get; init; } = string.Empty;
    public List<ResponseEntry> Responses { get; init; } = [];
}

public record ResponseEntry
{
    public string AnswerText { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
}

public record ChartDataPoint
{
    public string Date { get; init; } = string.Empty;
    public int Count { get; init; }
}
