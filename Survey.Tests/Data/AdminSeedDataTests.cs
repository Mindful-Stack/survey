using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Survey.Web.Data;

namespace Survey.Tests.Data;

public class AdminSeedDataTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _serviceProvider;

    public AdminSeedDataTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddDbContext<SurveyDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentity<IdentityUser, IdentityRole>()
            .AddEntityFrameworkStores<SurveyDbContext>();
        services.AddLogging();

        _serviceProvider = services.BuildServiceProvider();

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SurveyDbContext>();
        context.Database.EnsureCreated();
    }

    [Fact]
    public async Task InitializeAdmin_CreatesAdminUser()
    {
        using var scope = _serviceProvider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await SeedData.InitializeAdmin(userManager, roleManager);

        var admin = await userManager.FindByEmailAsync("admin@example.com");
        Assert.NotNull(admin);
        Assert.True(admin.EmailConfirmed);
    }

    [Fact]
    public async Task InitializeAdmin_Idempotent_DoesNotDuplicate()
    {
        using var scope = _serviceProvider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await SeedData.InitializeAdmin(userManager, roleManager);
        await SeedData.InitializeAdmin(userManager, roleManager);

        var users = userManager.Users.Where(u => u.Email == "admin@example.com").ToList();
        Assert.Single(users);
    }

    [Fact]
    public async Task InitializeAdmin_CreatesAdminRoleAndAssignsToUser()
    {
        using var scope = _serviceProvider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await SeedData.InitializeAdmin(userManager, roleManager);

        Assert.True(await roleManager.RoleExistsAsync(SeedData.AdminRole));
        var admin = await userManager.FindByEmailAsync("admin@example.com");
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, SeedData.AdminRole));
    }

    public void Dispose()
    {
        _serviceProvider.Dispose();
        _connection.Dispose();
    }
}
