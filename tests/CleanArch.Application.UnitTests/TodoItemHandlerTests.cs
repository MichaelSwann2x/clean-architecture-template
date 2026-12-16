using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Features.TodoItems;
using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CleanArch.Application.UnitTests;

public sealed class TodoItemHandlerTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task AddTodoItem_ToOwnedList_CreatesItem()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "user-1", Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new AddTodoItemCommandHandler(db, new TestCurrentUser { UserId = "user-1" }, new FixedDateTime(Now));
        var dueDate = Now.AddDays(2);

        var result = await handler.Handle(
            new AddTodoItemCommand(list.Id, "Write tests", "Cover handlers", Priority.High, dueDate),
            CancellationToken.None);

        Assert.True(result.Id > 0);
        Assert.Equal(list.Id, result.TodoListId);
        Assert.Equal("Write tests", result.Title);
        Assert.Equal("Cover handlers", result.Notes);
        Assert.Equal(Priority.High, result.Priority);
        Assert.Equal(dueDate, result.DueDate);
        Assert.False(result.IsDone);
        Assert.Equal(Now, result.CreatedAt);
        var saved = await db.TodoItems.SingleAsync();
        Assert.Equal(result.Id, saved.Id);
        Assert.Equal(list.Id, saved.TodoListId);
    }

    [Fact]
    public async Task AddTodoItem_ToListOwnedByOtherUser_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "owner", Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var handler = new AddTodoItemCommandHandler(db, new TestCurrentUser { UserId = "other" }, new FixedDateTime(Now));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new AddTodoItemCommand(list.Id, "Inject", null, Priority.Low, null), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateTodoItem_ChangesFields()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "user-1", Now);
        list.AddItem("Old", "old notes", Priority.Low, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var itemId = await db.TodoItems.Select(item => item.Id).SingleAsync();
        var handler = new UpdateTodoItemCommandHandler(db, new TestCurrentUser { UserId = "user-1" });
        var dueDate = Now.AddDays(5);

        var result = await handler.Handle(
            new UpdateTodoItemCommand(itemId, "New title", "new notes", Priority.High, dueDate),
            CancellationToken.None);

        Assert.Equal("New title", result.Title);
        Assert.Equal("new notes", result.Notes);
        Assert.Equal(Priority.High, result.Priority);
        Assert.Equal(dueDate, result.DueDate);
        var saved = await db.TodoItems.SingleAsync();
        Assert.Equal("New title", saved.Title);
    }

    [Fact]
    public async Task UpdateTodoItem_ForOtherUser_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "owner", Now);
        list.AddItem("Old", null, Priority.Low, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var itemId = await db.TodoItems.Select(item => item.Id).SingleAsync();
        var handler = new UpdateTodoItemCommandHandler(db, new TestCurrentUser { UserId = "other" });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UpdateTodoItemCommand(itemId, "Stolen", null, Priority.Low, null), CancellationToken.None));
    }

    [Fact]
    public async Task CompleteTodoItem_SetsDoneAndCompletedAt()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "user-1", Now);
        list.AddItem("Finish", null, Priority.Medium, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var itemId = await db.TodoItems.Select(item => item.Id).SingleAsync();
        var completedAt = Now.AddHours(3);
        var handler = new CompleteTodoItemCommandHandler(db, new TestCurrentUser { UserId = "user-1" }, new FixedDateTime(completedAt));

        var result = await handler.Handle(new CompleteTodoItemCommand(itemId), CancellationToken.None);

        Assert.True(result.IsDone);
        Assert.Equal(completedAt, result.CompletedAt);
        var saved = await db.TodoItems.SingleAsync();
        Assert.True(saved.IsDone);
        Assert.Equal(completedAt, saved.CompletedAt);
    }

    [Fact]
    public async Task CompleteTodoItem_Twice_ThrowsDomainException()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "user-1", Now);
        list.AddItem("Finish", null, Priority.Medium, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var itemId = await db.TodoItems.Select(item => item.Id).SingleAsync();
        var handler = new CompleteTodoItemCommandHandler(db, new TestCurrentUser { UserId = "user-1" }, new FixedDateTime(Now));

        await handler.Handle(new CompleteTodoItemCommand(itemId), CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new CompleteTodoItemCommand(itemId), CancellationToken.None));
    }

    [Fact]
    public async Task CompleteTodoItem_ForOtherUser_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "owner", Now);
        list.AddItem("Finish", null, Priority.Medium, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var itemId = await db.TodoItems.Select(item => item.Id).SingleAsync();
        var handler = new CompleteTodoItemCommandHandler(db, new TestCurrentUser { UserId = "other" }, new FixedDateTime(Now));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new CompleteTodoItemCommand(itemId), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteTodoItem_RemovesItem()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "user-1", Now);
        list.AddItem("Remove me", null, Priority.Low, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var itemId = await db.TodoItems.Select(item => item.Id).SingleAsync();
        var handler = new DeleteTodoItemCommandHandler(db, new TestCurrentUser { UserId = "user-1" });

        await handler.Handle(new DeleteTodoItemCommand(itemId), CancellationToken.None);

        Assert.Empty(await db.TodoItems.ToListAsync());
        var storedList = await db.TodoLists.Include(todoList => todoList.Items).SingleAsync();
        Assert.Empty(storedList.Items);
    }

    [Fact]
    public async Task DeleteTodoItem_ForOtherUser_ThrowsNotFound()
    {
        using var db = TestDb.Create();
        var list = TodoList.Create("Tasks", "owner", Now);
        list.AddItem("Keep me", null, Priority.Low, null, Now);
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        var itemId = await db.TodoItems.Select(item => item.Id).SingleAsync();
        var handler = new DeleteTodoItemCommandHandler(db, new TestCurrentUser { UserId = "other" });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new DeleteTodoItemCommand(itemId), CancellationToken.None));
        Assert.Single(await db.TodoItems.ToListAsync());
    }
}
