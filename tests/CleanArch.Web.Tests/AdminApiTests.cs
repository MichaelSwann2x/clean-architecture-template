using System.Net;
using System.Net.Http.Json;
using CleanArch.Application.Common.Models;
using CleanArch.Application.Features.Admin.Dtos;
using CleanArch.Application.Features.TodoLists.Dtos;
using Xunit;

namespace CleanArch.Web.Tests;

public sealed class AdminApiTests
{
    [Fact]
    public async Task AdminEndpoints_EnforceRoleAndAllowRoleAssignment()
    {
        await using var factory = new TestWebApplicationFactory();
        using var anonymous = factory.CreateClient();
        var userAuth = await TestHttp.RegisterAsync(anonymous, "user@example.com", "Password1", "Regular User");
        var userId = userAuth.User!.UserId;

        using var userClient = TestHttp.CreateClientWithToken(factory, userAuth.AccessToken!);
        Assert.Equal(HttpStatusCode.Forbidden, (await userClient.GetAsync("/api/admin/stats")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await userClient.GetAsync("/api/admin/users")).StatusCode);

        var adminAuth = await TestHttp.LoginAsync(
            anonymous,
            TestWebApplicationFactory.AdminEmail,
            TestWebApplicationFactory.AdminPassword);
        Assert.NotNull(adminAuth.User);
        Assert.Contains("Administrator", adminAuth.User!.Roles);
        using var adminClient = TestHttp.CreateClientWithToken(factory, adminAuth.AccessToken!);

        var list = await TestHttp.ReadAsync<TodoListSummaryDto>(
            await userClient.PostAsJsonAsync("/api/todolists", new { title = "User list" }));
        var itemResponse = await userClient.PostAsJsonAsync(
            $"/api/todolists/{list.Id}/items",
            new { title = "Task", priority = "High" });
        Assert.Equal(HttpStatusCode.Created, itemResponse.StatusCode);

        var stats = await TestHttp.ReadAsync<AdminStatsDto>(await adminClient.GetAsync("/api/admin/stats"));
        Assert.Equal(2, stats.UserCount);
        Assert.Equal(1, stats.ListCount);
        Assert.Equal(1, stats.ItemCount);
        Assert.Equal(0, stats.CompletedItemCount);

        var usersResponse = await adminClient.GetAsync("/api/admin/users?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, usersResponse.StatusCode);
        var users = await TestHttp.ReadAsync<PagedResult<UserInfo>>(usersResponse);
        Assert.Equal(2, users.TotalCount);
        Assert.Contains(users.Items, user => user.Email == "user@example.com");

        var assignResponse = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{userId}/roles",
            new { roles = new[] { "Administrator", "User" } });
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        var promoted = await TestHttp.ReadAsync<UserInfo>(assignResponse);
        Assert.Contains("Administrator", promoted.Roles);

        var badRoleResponse = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{userId}/roles",
            new { roles = new[] { "Owner" } });
        Assert.Equal(HttpStatusCode.BadRequest, badRoleResponse.StatusCode);

        var relogin = await TestHttp.LoginAsync(anonymous, "user@example.com", "Password1");
        using var promotedClient = TestHttp.CreateClientWithToken(factory, relogin.AccessToken!);
        Assert.Equal(HttpStatusCode.OK, (await promotedClient.GetAsync("/api/admin/stats")).StatusCode);
    }
}
