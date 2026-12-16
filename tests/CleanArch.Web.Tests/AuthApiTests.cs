using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CleanArch.Application.Common.Models;
using Xunit;

namespace CleanArch.Web.Tests;

public sealed class AuthApiTests
{
    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RegisterLoginAndMe_WorkEndToEnd()
    {
        await using var factory = new TestWebApplicationFactory();
        using var anonymous = factory.CreateClient();

        var registered = await TestHttp.RegisterAsync(anonymous, "jane@example.com", "Password1", "Jane Doe");
        Assert.False(string.IsNullOrWhiteSpace(registered.AccessToken));
        Assert.NotNull(registered.User);
        Assert.Equal("jane@example.com", registered.User!.Email);
        Assert.Contains("User", registered.User.Roles);

        var loggedIn = await TestHttp.LoginAsync(anonymous, "jane@example.com", "Password1");
        Assert.False(string.IsNullOrWhiteSpace(loggedIn.AccessToken));

        using var authed = TestHttp.CreateClientWithToken(factory, loggedIn.AccessToken!);
        var meResponse = await authed.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await TestHttp.ReadAsync<UserInfo>(meResponse);
        Assert.Equal("jane@example.com", me.Email);
        Assert.Equal("Jane Doe", me.DisplayName);
        Assert.Contains("User", me.Roles);
    }

    [Fact]
    public async Task Register_WithInvalidInput_Returns400WithProblemDetails()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = "bad", password = "short", displayName = "A" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("Password", out _));
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns400()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        await TestHttp.RegisterAsync(client, "jane@example.com", "Password1", "Jane Doe");

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = "jane@example.com", password = "Password1", displayName = "Jane Again" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongCredentials_Returns401()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();
        await TestHttp.RegisterAsync(client, "jane@example.com", "Password1", "Jane Doe");

        var wrongPassword = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "jane@example.com", password = "WrongPass1" });
        var unknownEmail = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "nobody@example.com", password = "Password1" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoints_WithoutToken_Return401()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var responses = new[]
        {
            await client.GetAsync("/api/todolists"),
            await client.PostAsJsonAsync("/api/todolists", new { title = "Work" }),
            await client.GetAsync("/api/auth/me")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
    }
}
