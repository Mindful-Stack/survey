using Microsoft.AspNetCore.Identity;
using Survey.Web.Models;

namespace Survey.Web.Data;

public static class SeedData
{
    public const string AdminRole = "Admin";

    public static async Task InitializeAdmin(
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        if (!await roleManager.RoleExistsAsync(AdminRole))
            await roleManager.CreateAsync(new IdentityRole(AdminRole));

        const string adminEmail = "admin@example.com";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };
            await userManager.CreateAsync(admin, "ChangeMe123!");
        }

        if (!await userManager.IsInRoleAsync(admin, AdminRole))
            await userManager.AddToRoleAsync(admin, AdminRole);
    }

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
