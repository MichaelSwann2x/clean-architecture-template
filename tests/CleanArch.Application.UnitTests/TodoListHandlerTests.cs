using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Features.TodoLists;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CleanArch.Application.UnitTests;

public sealed class TodoListHandlerTests
{
    private static readonly DateTime Now = new(2026, 2, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateTodoList_SetsOwnerAndReturnsSummary()
    {
        using var db = TestDb.Create();
        var currentUser = new TestCurrentUser { UserId = "user-1" };
        var handler = new CreateTodoListCommandHandler(db, currentUser, new FixedDateTime(Now));

        var result = await handler.Handle(new CreateTodoListCommand("  Plan week  "), CancellationToken.None);

        Assert.True(result.Id > 0);
        Assert.Equal("Plan week", result.Title);
        Assert.Equal(0, result.ItemCount);
        Assert.Equal(0, result.CompletedCount);
        Assert.Equal(Now, result.CreatedAt);
        var saved = await db.TodoLists.SingleAsync();
        Assert.Equal("user-1", saved.OwnerId);
        Assert.Equal("Plan week", saved.Title);
    }

    [Fact]
    public async Task CreateTodoList_WhenNotAuthenticated_ThrowsForbidden()
    {
        using var db = TestDb.Create();
        var handler = new CreateTodoListCommandHandler(db, new TestCurrentUser(), new FixedDateTime(Now));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(new CreateTodoListCommand("Plan week"), CancellationToken.None));
    }

    [Fact]
    public async Task RenameTodoList_UpdatesTitle()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Old title", "user-1", Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new RenameTodoListCommandHandler(db, new TestCurrentUser { UserId = "user-1" });

        var result = await handler.Handle(new RenameTodoListCommand(list.Id, "New title"), CancellationToken.None);

        Assert.Equal("New title", result.Title);
        Assert.Equal("New title", (await db.TodoLists.FindAsync(list.Id))!.Title);
    }

    [Fact]
    public async Task RenameTodoList_ForOtherUser_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Private", "owner", Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new RenameTodoListCommandHandler(db, new TestCurrentUser { UserId = "other" });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new RenameTodoListCommand(list.Id, "Taken over"), CancellationToken.None));
    }

    [Fact]
    public async Task RenameTodoList_WhenMissing_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var handler = new RenameTodoListCommandHandler(db, new TestCurrentUser { UserId = "user-1" });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new RenameTodoListCommand(12345, "Missing"), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteTodoList_RemovesListAndItems()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Temporary", "user-1", Now);
        list.AddItem("First", null, Priority.Low, null, Now);
        list.AddItem("Second", null, Priority.High, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new DeleteTodoListCommandHandler(db, new TestCurrentUser { UserId = "user-1" });

        await handler.Handle(new DeleteTodoListCommand(list.Id), CancellationToken.None);

        Assert.Empty(await db.TodoLists.ToListAsync());
        Assert.Empty(await db.TodoItems.ToListAsync());
    }

    [Fact]
    public async Task DeleteTodoList_ForOtherUser_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Private", "owner", Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new DeleteTodoListCommandHandler(db, new TestCurrentUser { UserId = "other" });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteTodoListCommand(list.Id), CancellationToken.None));
        Assert.Single(await db.TodoLists.ToListAsync());
    }

    [Fact]
    public async Task GetTodoLists_ReturnsOnlyOwnedListsWithCounts()
    {
        using var db = TestDb.Create();
        var first = TodoList.Create("Mine", "user-1", Now);
        var milk = first.AddItem("Milk", null, Priority.Low, null, Now);
        first.CompleteItem(milk.Id, Now.AddHours(1));
        first.AddItem("Bread", null, Priority.Medium, null, Now);
        db.TodoLists.Add(first);
        db.TodoLists.Add(TodoList.Create("Also mine", "user-1", Now.AddMinutes(5)));
        db.TodoLists.Add(TodoList.Create("Someone else", "user-2", Now));
        await db.SaveChangesAsync();
        var handler = new GetTodoListsQueryHandler(db, new TestCurrentUser { UserId = "user-1" });

        var result = await handler.Handle(new GetTodoListsQuery(), CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, item => item.Title == "Someone else");
        var mine = Assert.Single(result, item => item.Title == "Mine");
        Assert.Equal(2, mine.ItemCount);
        Assert.Equal(1, mine.CompletedCount);
        Assert.Equal("Also mine", result[0].Title);
    }

    [Fact]
    public async Task GetTodoListById_ReturnsDetailWithItems()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Groceries", "user-1", Now);
        list.AddItem("Milk", "two litres", Priority.High, Now.AddDays(1), Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new GetTodoListByIdQueryHandler(db, new TestCurrentUser { UserId = "user-1" });

        var result = await handler.Handle(new GetTodoListByIdQuery(list.Id), CancellationToken.None);

        Assert.Equal(list.Id, result.Id);
        Assert.Equal("Groceries", result.Title);
        var item = Assert.Single(result.Items);
        Assert.Equal("Milk", item.Title);
        Assert.Equal(Priority.High, item.Priority);
        Assert.Equal("two litres", item.Notes);
        Assert.Equal(list.Id, item.TodoListId);
    }

    [Fact]
    public async Task GetTodoListById_ForOtherUser_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Private", "owner", Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new GetTodoListByIdQueryHandler(db, new TestCurrentUser { UserId = "other" });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetTodoListByIdQuery(list.Id), CancellationToken.None));
    }
}
