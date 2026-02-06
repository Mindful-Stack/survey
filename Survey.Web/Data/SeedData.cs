using Survey.Web.Models;

namespace Survey.Web.Data;

public static class SeedData
{
    public static void Initialize(SurveyDbContext context)
    {
        if (context.SurveyForms.Any())
            return;

        context.SurveyForms.Add(new SurveyForm
        {
            Title = "Customer Feedback Survey",
            Description = "Help us improve our service by answering a few questions.",
            IsActive = true,
            Questions =
            [
                new Question { Text = "What do you like most about our service?", DisplayOrder = 1 },
                new Question { Text = "What could we improve?", DisplayOrder = 2 },
                new Question { Text = "Any additional comments?", DisplayOrder = 3 }
            ]
        });

        context.SaveChanges();
    }
}
