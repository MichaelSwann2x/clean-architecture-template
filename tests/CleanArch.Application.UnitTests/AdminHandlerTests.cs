using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Models;
using CleanArch.Application.Features.Admin;
using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enums;
using Xunit;

namespace CleanArch.Application.UnitTests;

public sealed class AdminHandlerTests
{
    private static readonly DateTime Now = new(2026, 4, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetAdminStats_ForRegularUser_ThrowsForbidden()
    {
        using var db = TestDb.Create();
        var handler = new GetAdminStatsQueryHandler(
            db,
            new TestCurrentUser { UserId = "user-1", IsAdmin = false },
            new FakeIdentityService());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(new GetAdminStatsQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task GetAdminStats_ForAdmin_ReturnsCounts()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("One", "user-1", Now);
        var done = list.AddItem("Done", null, Priority.Low, null, Now);
        list.CompleteItem(done.Id, Now);
        list.AddItem("Open", null, Priority.High, null, Now);
        db.TodoLists.Add(list);

        var secondList = TodoList.Create("Two", "user-2", Now);
        secondList.AddItem("Another", null, Priority.Medium, null, Now);
        db.TodoLists.Add(secondList);
        await db.SaveChangesAsync();

        var handler = new GetAdminStatsQueryHandler(
            db,
            new TestCurrentUser { UserId = "admin", IsAdmin = true },
            new FakeIdentityService { UserCount = 7 });

        var stats = await handler.Handle(new GetAdminStatsQuery(), CancellationToken.None);

        Assert.Equal(7, stats.UserCount);
        Assert.Equal(2, stats.ListCount);
        Assert.Equal(3, stats.ItemCount);
        Assert.Equal(1, stats.CompletedItemCount);
    }

    [Fact]
    public async Task GetUsers_ForRegularUser_ThrowsForbidden()
    {
        var handler = new GetUsersQueryHandler(
            new TestCurrentUser { UserId = "user-1", IsAdmin = false },
            new FakeIdentityService());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(new GetUsersQuery(1, 20), CancellationToken.None));
    }

    [Fact]
    public async Task GetUsers_ForAdmin_ReturnsIdentityPage()
    {
        var identity = new FakeIdentityService
        {
            AllUsersResult = new PagedResult<UserInfo>(
                new[] { new UserInfo("user-1", "jane@example.com", "Jane", new[] { "User" }) },
                2,
                10,
                11)
        };
        var handler = new GetUsersQueryHandler(new TestCurrentUser { UserId = "admin", IsAdmin = true }, identity);

        var result = await handler.Handle(new GetUsersQuery(2, 10), CancellationToken.None);

        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(11, result.TotalCount);
        Assert.Equal("jane@example.com", Assert.Single(result.Items).Email);
    }

    [Fact]
    public async Task AssignRoles_ForAdmin_NormalizesAndDeduplicatesRoles()
    {
        var identity = new FakeIdentityService();
        identity.Users.Add(new UserInfo("user-2", "two@example.com", "Two", new[] { "User" }));
        var handler = new AssignRolesCommandHandler(new TestCurrentUser { UserId = "admin", IsAdmin = true }, identity);

        var result = await handler.Handle(
            new AssignRolesCommand("user-2", new[] { "administrator", "USER", "Administrator" }),
            CancellationToken.None);

        var call = Assert.Single(identity.AssignedRoles);
        Assert.Equal("user-2", call.UserId);
        Assert.Equal(new[] { "Administrator", "User" }, call.Roles);
        Assert.Contains("Administrator", result.Roles);
        Assert.Contains("User", result.Roles);
    }

    [Fact]
    public async Task AssignRoles_WhenUserMissing_ThrowsNotFound()
    {
        var identity = new FakeIdentityService { AssignRolesUserFound = false };
        var handler = new AssignRolesCommandHandler(new TestCurrentUser { UserId = "admin", IsAdmin = true }, identity);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AssignRolesCommand("missing", new[] { "User" }), CancellationToken.None));
    }

    [Fact]
    public async Task AssignRoles_WhenIdentityFails_ThrowsInvalidOperation()
    {
        var identity = new FakeIdentityService { AssignRolesSucceeded = false };
        var handler = new AssignRolesCommandHandler(new TestCurrentUser { UserId = "admin", IsAdmin = true }, identity);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new AssignRolesCommand("user-2", new[] { "User" }), CancellationToken.None));
    }

    [Fact]
    public async Task AssignRoles_ForRegularUser_ThrowsForbidden()
    {
        var handler = new AssignRolesCommandHandler(
            new TestCurrentUser { UserId = "user-1", IsAdmin = false },
            new FakeIdentityService());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(new AssignRolesCommand("user-2", new[] { "Administrator" }), CancellationToken.None));
    }

    [Fact]
    public async Task AssignRoles_WithUnknownRole_ThrowsDomainException()
    {
        var handler = new AssignRolesCommandHandler(
            new TestCurrentUser { UserId = "admin", IsAdmin = true },
            new FakeIdentityService());

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new AssignRolesCommand("user-2", new[] { "Owner" }), CancellationToken.None));
    }
}
