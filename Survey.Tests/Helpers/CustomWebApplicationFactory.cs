using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Survey.Web.Data;

namespace Survey.Tests.Helpers;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        var options = new DbContextOptionsBuilder<SurveyDbContext>()
            .UseSqlite(_connection)
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;

        // Create schema via EnsureCreated (provider-agnostic), then populate
        // __EFMigrationsHistory so Migrate() in Program.cs sees nothing to do.
        using (var context = new SurveyDbContext(options))
        {
            context.Database.EnsureCreated();

            context.Database.ExecuteSqlRaw(
                """
                CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                    "MigrationId" TEXT NOT NULL PRIMARY KEY,
                    "ProductVersion" TEXT NOT NULL
                )
                """);

            foreach (var migration in context.Database.GetMigrations())
            {
                context.Database.ExecuteSqlRaw(
                    """INSERT OR IGNORE INTO "__EFMigrationsHistory" VALUES ({0}, {1})""",
                    migration, "10.0.2");
            }
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<SurveyDbContext>));
            services.RemoveAll(typeof(DbContextOptions));
            services.AddSingleton(options);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
