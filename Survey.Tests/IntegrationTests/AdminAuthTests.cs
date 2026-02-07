using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Survey.Tests.Helpers;

namespace Survey.Tests.IntegrationTests;

public class AdminAuthTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AdminAuthTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Anonymous_AdminPage_RedirectsToLogin()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Admin");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Admin/Login", response.Headers.Location?.PathAndQuery);
    }

    [Fact]
    public async Task Anonymous_LoginPage_Returns200()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Admin/Login");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminUser_AdminPage_Returns200()
    {
        var client = await LoginAsAsync("admin@example.com", "ChangeMe123!");

        var response = await client.GetAsync("/Admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task NonAdminUser_AdminPage_RedirectsToAccessDenied()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            if (await userManager.FindByEmailAsync("nonadmin@example.com") is null)
            {
                var user = new IdentityUser
                {
                    UserName = "nonadmin@example.com",
                    Email = "nonadmin@example.com",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(user, "UserPass123!");
            }
        }

        var client = await LoginAsAsync("nonadmin@example.com", "UserPass123!");

        var response = await client.GetAsync("/Admin");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("AccessDenied", response.Headers.Location?.PathAndQuery ?? "");
    }

    private async Task<HttpClient> LoginAsAsync(string email, string password)
    {
        var client = _factory.CreateDefaultClient(new CookieContainerHandler());

        var loginPage = await client.GetAsync("/Admin/Login");
        var html = await loginPage.Content.ReadAsStringAsync();
        var token = Regex.Match(html, @"name=""__RequestVerificationToken"".*?value=""([^""]+)""").Groups[1].Value;

        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["__RequestVerificationToken"] = token
        });

        var loginResponse = await client.PostAsync("/Admin/Login", content);
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        return client;
    }
}
