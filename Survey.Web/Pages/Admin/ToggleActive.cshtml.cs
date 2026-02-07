using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Survey.Web.Data;

namespace Survey.Web.Pages.Admin;

public class ToggleActiveModel(SurveyDbContext context) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Admin/Index");

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var survey = await context.SurveyForms.FindAsync(id);
        if (survey is null)
            return NotFound();

        survey.IsActive = !survey.IsActive;
        await context.SaveChangesAsync();

        return RedirectToPage("/Admin/Index");
    }
}
