using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JaviDesk.API.Security;
using JaviDesk.Application.Auth;
using JaviDesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace JaviDesk.Tests;

public class AuthTests
{
    private sealed class TestMailer : IRecoveryMailer
    {
        public bool IsConfigured { get; set; }
        public TaskCompletionSource<string> Code { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task SendAsync(string email, string token, CancellationToken ct)
        {
            Assert.Equal("test@example.invalid", email);
            Code.SetResult(token);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task PasswordLifecycle()
    {
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        var mailer = new TestMailer();
        using var root = new WebApplicationFactory<PasswordRecovery>();
        using var app = root.WithWebHostBuilder(builder => builder
            .UseSetting("Smtp:Host", "")
            .ConfigureServices(services =>
            {
                services.AddSingleton<IRecoveryMailer>(mailer);
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(db));
            }));
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(context.Database.IsSqlite());
        await context.Database.EnsureCreatedAsync();

        var swagger = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        Assert.Equal("bearer", swagger.GetProperty("components").GetProperty("securitySchemes")
            .GetProperty("Bearer").GetProperty("scheme").GetString());

        const string email = "test@example.invalid";
        const string password = "Original-001!";
        const string changed = "Changed-002!";
        const string reset = "Recovered-003!";
        async Task<HttpResponseMessage> Post(string path, object body, HttpStatusCode expected)
        {
            var response = await client.PostAsJsonAsync("/api/auth/" + path, body);
            Assert.True(response.StatusCode == expected, $"{path}: {response.StatusCode}, expected {expected}");
            return response;
        }
        async Task<string?> Authenticate(string path, object body)
        {
            var response = await Post(path, body, HttpStatusCode.OK);
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            client.DefaultRequestHeaders.Authorization = new("Bearer",
                json.GetProperty("data").GetProperty("accessToken").GetString());
            return json.GetProperty("data").GetProperty("refreshToken").GetString();
        }

        var change = new { currentPassword = password, newPassword = changed };
        await Post("change-password", change, HttpStatusCode.Unauthorized);
        Assert.Null(await Authenticate("guest", new {}));
        await Post("change-password", change, HttpStatusCode.Forbidden);
        var first = await Authenticate("register", new { email, password, displayName = "Tester" });
        Assert.NotNull(first);
        await Post("change-password", new { currentPassword = "wrong", newPassword = changed }, HttpStatusCode.BadRequest);
        await Post("change-password", change, HttpStatusCode.OK);
        await Post("refresh", new { refreshToken = first }, HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/devices")).StatusCode);
        await Post("login", new { email, password }, HttpStatusCode.Unauthorized);
        var beforeReset = await Authenticate("login", new { email, password = changed });
        await Post("forgot-password", new { email }, HttpStatusCode.ServiceUnavailable);

        mailer.IsConfigured = true;
        await Post("forgot-password", new { email = "unknown@example.invalid" }, HttpStatusCode.Accepted);
        await Post("forgot-password", new { email }, HttpStatusCode.Accepted);
        var token = await mailer.Code.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Post("reset-password", new { email, token = "invalid", newPassword = reset }, HttpStatusCode.BadRequest);
        await Post("reset-password", new { email, token, newPassword = reset }, HttpStatusCode.OK);
        await Post("refresh", new { refreshToken = beforeReset }, HttpStatusCode.Unauthorized);
        await Post("reset-password", new { email, token, newPassword = password }, HttpStatusCode.BadRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/devices")).StatusCode);
        var original = await Authenticate("login", new { email, password = reset });
        client.DefaultRequestHeaders.Authorization = null;
        await Post("refresh", new { refreshToken = "invalid" }, HttpStatusCode.Unauthorized);
        var rotated = await Authenticate("refresh", new { refreshToken = original });
        Assert.NotNull(rotated);
        Assert.NotEqual(original, rotated);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/devices")).StatusCode);
        await Post("refresh", new { refreshToken = original }, HttpStatusCode.Unauthorized);
        await Post("refresh", new { refreshToken = rotated }, HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/devices")).StatusCode);

        var other = await Authenticate("login", new { email, password = reset });
        var active = await Authenticate("login", new { email, password = reset });
        await Post("logout", new { refreshToken = active }, HttpStatusCode.NoContent);
        await Post("refresh", new { refreshToken = active }, HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/devices")).StatusCode);
        await Authenticate("refresh", new { refreshToken = other });
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/devices")).StatusCode);
    }

    [Fact]
    public void RotationCannotExtendExpiration()
    {
        var expires = DateTime.UtcNow.AddDays(7);
        var session = new Domain.Users.RefreshSession { PasswordVersion = "test", ExpiresUtc = expires };
        Assert.True(session.Rotate(session.Version, expires.AddSeconds(-1)));
        Assert.False(session.Rotate(session.Version, expires));
    }
}
