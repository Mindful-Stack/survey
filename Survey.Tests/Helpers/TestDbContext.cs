using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Survey.Web.Data;

namespace Survey.Tests.Helpers;

public static class TestDbContext
{
    public static SurveyDbContext Create()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<SurveyDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new SurveyDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
