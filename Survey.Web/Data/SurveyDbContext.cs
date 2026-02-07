using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Models;

namespace Survey.Web.Data;

public class SurveyDbContext(DbContextOptions<SurveyDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<SurveyForm> SurveyForms => Set<SurveyForm>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Response> Responses => Set<Response>();
}
