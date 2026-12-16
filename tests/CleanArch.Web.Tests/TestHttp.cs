using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CleanArch.Application.Common.Models;
using Xunit;

namespace CleanArch.Web.Tests;

internal static class TestHttp
{
    public static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    public static async Task<AuthResult> RegisterAsync(HttpClient client, string email, string password, string displayName)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email, password, displayName });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Register failed with {(int)response.StatusCode}: {body}");
        var result = JsonSerializer.Deserialize<AuthResult>(body, JsonOptions);
        Assert.NotNull(result);
        return result!;
    }

    public static async Task<AuthResult> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Login failed with {(int)response.StatusCode}: {body}");
        var result = JsonSerializer.Deserialize<AuthResult>(body, JsonOptions);
        Assert.NotNull(result);
        return result!;
    }

    public static HttpClient CreateClientWithToken(TestWebApplicationFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Request failed with {(int)response.StatusCode}: {body}");
        var value = JsonSerializer.Deserialize<T>(body, JsonOptions);
        Assert.NotNull(value);
        return value!;
    }
}
