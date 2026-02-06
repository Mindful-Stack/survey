using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;
using Survey.Web.Models;

namespace Survey.Web.Pages;

public class IndexModel(SurveyDbContext context) : PageModel
{
    public List<SurveyForm> Surveys { get; set; } = [];

    public async Task OnGetAsync()
    {
        Surveys = await context.SurveyForms
            .Where(s => s.IsActive)
            .ToListAsync();
    }
}
