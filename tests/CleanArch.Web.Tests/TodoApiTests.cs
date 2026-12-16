using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CleanArch.Application.Features.TodoItems.Dtos;
using CleanArch.Application.Features.TodoLists.Dtos;
using CleanArch.Domain.Enums;
using Xunit;

namespace CleanArch.Web.Tests;

public sealed class TodoApiTests
{
    [Fact]
    public async Task FullTodoFlow_WorksForOwner()
    {
        await using var factory = new TestWebApplicationFactory();
        using var anonymous = factory.CreateClient();
        var auth = await TestHttp.RegisterAsync(anonymous, "owner@example.com", "Password1", "Owner");
        using var client = TestHttp.CreateClientWithToken(factory, auth.AccessToken!);

        var createListResponse = await client.PostAsJsonAsync("/api/todolists", new { title = "Work" });
        Assert.Equal(HttpStatusCode.Created, createListResponse.StatusCode);
        var list = await TestHttp.ReadAsync<TodoListSummaryDto>(createListResponse);
        Assert.Equal("Work", list.Title);
        Assert.Equal(0, list.ItemCount);

        var dueDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var addItemResponse = await client.PostAsJsonAsync(
            $"/api/todolists/{list.Id}/items",
            new { title = "Write report", notes = "Draft first", priority = "High", dueDate });
        Assert.Equal(HttpStatusCode.Created, addItemResponse.StatusCode);
        var item = await TestHttp.ReadAsync<TodoItemDto>(addItemResponse);
        Assert.Equal(list.Id, item.TodoListId);
        Assert.Equal("Write report", item.Title);
        Assert.Equal("Draft first", item.Notes);
        Assert.Equal(Priority.High, item.Priority);
        Assert.False(item.IsDone);

        var detailResponse = await client.GetAsync($"/api/todolists/{list.Id}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await TestHttp.ReadAsync<TodoListDetailDto>(detailResponse);
        Assert.Single(detail.Items);
        Assert.Equal(item.Id, detail.Items[0].Id);

        var completeResponse = await client.PostAsync($"/api/todoitems/{item.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        var completed = await TestHttp.ReadAsync<TodoItemDto>(completeResponse);
        Assert.True(completed.IsDone);
        Assert.NotNull(completed.CompletedAt);

        var summaries = await TestHttp.ReadAsync<List<TodoListSummaryDto>>(await client.GetAsync("/api/todolists"));
        var summary = Assert.Single(summaries);
        Assert.Equal(1, summary.ItemCount);
        Assert.Equal(1, summary.CompletedCount);

        var renameResponse = await client.PutAsJsonAsync($"/api/todolists/{list.Id}", new { title = "Work v2" });
        Assert.Equal(HttpStatusCode.OK, renameResponse.StatusCode);
        var renamed = await TestHttp.ReadAsync<TodoListSummaryDto>(renameResponse);
        Assert.Equal("Work v2", renamed.Title);
        Assert.Equal(1, renamed.CompletedCount);

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/todoitems/{item.Id}",
            new { title = "Write final report", notes = (string?)null, priority = "Medium", dueDate = (DateTime?)null });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await TestHttp.ReadAsync<TodoItemDto>(updateResponse);
        Assert.Equal("Write final report", updated.Title);
        Assert.Equal(Priority.Medium, updated.Priority);
        Assert.Null(updated.Notes);
        Assert.Null(updated.DueDate);

        var deleteItemResponse = await client.DeleteAsync($"/api/todoitems/{item.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteItemResponse.StatusCode);
        var detailAfterDelete = await TestHttp.ReadAsync<TodoListDetailDto>(
            await client.GetAsync($"/api/todolists/{list.Id}"));
        Assert.Empty(detailAfterDelete.Items);

        var deleteListResponse = await client.DeleteAsync($"/api/todolists/{list.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteListResponse.StatusCode);
        var missingResponse = await client.GetAsync($"/api/todolists/{list.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task Users_AreIsolatedFromEachOthersData()
    {
        await using var factory = new TestWebApplicationFactory();
        using var anonymous = factory.CreateClient();
        var aliceAuth = await TestHttp.RegisterAsync(anonymous, "alice@example.com", "Password1", "Alice");
        var bobAuth = await TestHttp.RegisterAsync(anonymous, "bob@example.com", "Password1", "Bob");
        using var alice = TestHttp.CreateClientWithToken(factory, aliceAuth.AccessToken!);
        using var bob = TestHttp.CreateClientWithToken(factory, bobAuth.AccessToken!);

        var list = await TestHttp.ReadAsync<TodoListSummaryDto>(
            await alice.PostAsJsonAsync("/api/todolists", new { title = "Alice private" }));
        var item = await TestHttp.ReadAsync<TodoItemDto>(
            await alice.PostAsJsonAsync($"/api/todolists/{list.Id}/items", new { title = "Secret", priority = "Low" }));

        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/todolists/{list.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.PutAsJsonAsync($"/api/todolists/{list.Id}", new { title = "Stolen" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.PostAsJsonAsync($"/api/todolists/{list.Id}/items", new { title = "Injected", priority = "Low" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.PostAsync($"/api/todoitems/{item.Id}/complete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync($"/api/todoitems/{item.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync($"/api/todolists/{list.Id}")).StatusCode);

        var bobLists = await TestHttp.ReadAsync<List<TodoListSummaryDto>>(await bob.GetAsync("/api/todolists"));
        Assert.Empty(bobLists);
        var aliceDetail = await TestHttp.ReadAsync<TodoListDetailDto>(await alice.GetAsync($"/api/todolists/{list.Id}"));
        var remaining = Assert.Single(aliceDetail.Items);
        Assert.Equal("Secret", remaining.Title);
        Assert.False(remaining.IsDone);
    }

    [Fact]
    public async Task ValidationFailure_Returns400ProblemDetails()
    {
        await using var factory = new TestWebApplicationFactory();
        using var anonymous = factory.CreateClient();
        var auth = await TestHttp.RegisterAsync(anonymous, "owner@example.com", "Password1", "Owner");
        using var client = TestHttp.CreateClientWithToken(factory, auth.AccessToken!);

        var response = await client.PostAsJsonAsync("/api/todolists", new { title = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Title", out _));
    }

    [Fact]
    public async Task CompletingItemTwice_Returns409Conflict()
    {
        await using var factory = new TestWebApplicationFactory();
        using var anonymous = factory.CreateClient();
        var auth = await TestHttp.RegisterAsync(anonymous, "owner@example.com", "Password1", "Owner");
        using var client = TestHttp.CreateClientWithToken(factory, auth.AccessToken!);

        var list = await TestHttp.ReadAsync<TodoListSummaryDto>(
            await client.PostAsJsonAsync("/api/todolists", new { title = "Work" }));
        var item = await TestHttp.ReadAsync<TodoItemDto>(
            await client.PostAsJsonAsync($"/api/todolists/{list.Id}/items", new { title = "Task", priority = "Low" }));

        var first = await client.PostAsync($"/api/todoitems/{item.Id}/complete", null);
        var second = await client.PostAsync($"/api/todoitems/{item.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var body = await second.Content.ReadAsStringAsync();
        Assert.Contains("already completed", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnknownIds_Return404()
    {
        await using var factory = new TestWebApplicationFactory();
        using var anonymous = factory.CreateClient();
        var auth = await TestHttp.RegisterAsync(anonymous, "owner@example.com", "Password1", "Owner");
        using var client = TestHttp.CreateClientWithToken(factory, auth.AccessToken!);

        var responses = new[]
        {
            await client.GetAsync("/api/todolists/99999"),
            await client.PutAsJsonAsync("/api/todolists/99999", new { title = "Missing" }),
            await client.PostAsJsonAsync("/api/todolists/99999/items", new { title = "Task", priority = "Low" }),
            await client.PutAsJsonAsync("/api/todoitems/99999", new { title = "Task", priority = "Low" }),
            await client.PostAsync("/api/todoitems/99999/complete", null),
            await client.DeleteAsync("/api/todoitems/99999")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
    }
}
