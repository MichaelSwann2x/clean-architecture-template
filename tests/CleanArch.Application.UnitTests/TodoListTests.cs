using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enums;
using CleanArch.Domain.Events;
using Xunit;

namespace CleanArch.Application.UnitTests;

public sealed class TodoListTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_SetsPropertiesAndRaisesCreatedEvent()
    {
        var list = TodoList.Create("  Groceries  ", "user-1", Now);

        Assert.Equal("Groceries", list.Title);
        Assert.Equal("user-1", list.OwnerId);
        Assert.Equal(Now, list.CreatedAt);
        Assert.Empty(list.Items);
        var domainEvent = Assert.Single(list.DomainEvents);
        var createdEvent = Assert.IsType<TodoListCreatedEvent>(domainEvent);
        Assert.Same(list, createdEvent.TodoList);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankTitle_Throws(string title)
    {
        Assert.Throws<DomainException>(() => TodoList.Create(title, "user-1", Now));
    }

    [Fact]
    public void Create_WithTooLongTitle_Throws()
    {
        var title = new string('a', 201);

        Assert.Throws<DomainException>(() => TodoList.Create(title, "user-1", Now));
    }

    [Fact]
    public void Create_WithBlankOwner_Throws()
    {
        Assert.Throws<DomainException>(() => TodoList.Create("Groceries", "  ", Now));
    }

    [Fact]
    public void Rename_TrimsTitle()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);

        list.Rename("  Weekend shopping ");

        Assert.Equal("Weekend shopping", list.Title);
    }

    [Fact]
    public void Rename_WithBlankTitle_Throws()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);

        Assert.Throws<DomainException>(() => list.Rename("   "));
    }

    [Fact]
    public void AddItem_AddsItemAndRaisesCreatedEvent()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);
        var dueDate = Now.AddDays(3);

        var item = list.AddItem("  Milk ", "two litres", Priority.High, dueDate, Now);

        Assert.Equal("Milk", item.Title);
        Assert.Equal("two litres", item.Notes);
        Assert.Equal(Priority.High, item.Priority);
        Assert.Equal(dueDate, item.DueDate);
        Assert.Equal(Now, item.CreatedAt);
        Assert.False(item.IsDone);
        Assert.Same(item, Assert.Single(list.Items));
        Assert.Contains(list.DomainEvents, domainEvent => domainEvent is TodoItemCreatedEvent created && created.Item == item);
    }

    [Fact]
    public void AddItem_WithTooLongNotes_Throws()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);
        var notes = new string('n', 1001);

        Assert.Throws<DomainException>(() => list.AddItem("Milk", notes, Priority.Low, null, Now));
    }

    [Fact]
    public void AddItem_WithInvalidPriority_Throws()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);

        Assert.Throws<DomainException>(() => list.AddItem("Milk", null, (Priority)99, null, Now));
    }

    [Fact]
    public void UpdateItem_ChangesEditableFields()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);
        var item = list.AddItem("Milk", null, Priority.Low, null, Now);
        var dueDate = Now.AddDays(1);

        list.UpdateItem(item.Id, "  Whole milk ", "  organic ", Priority.Medium, dueDate);

        Assert.Equal("Whole milk", item.Title);
        Assert.Equal("organic", item.Notes);
        Assert.Equal(Priority.Medium, item.Priority);
        Assert.Equal(dueDate, item.DueDate);
    }

    [Fact]
    public void UpdateItem_WithUnknownId_Throws()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);

        Assert.Throws<DomainException>(() => list.UpdateItem(999, "Milk", null, Priority.Low, null));
    }

    [Fact]
    public void CompleteItem_MarksDoneAndRaisesCompletedEvent()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);
        var item = list.AddItem("Milk", null, Priority.Low, null, Now);
        var completedAt = Now.AddHours(2);

        list.CompleteItem(item.Id, completedAt);

        Assert.True(item.IsDone);
        Assert.Equal(completedAt, item.CompletedAt);
        Assert.Contains(list.DomainEvents, domainEvent => domainEvent is TodoItemCompletedEvent completed && completed.Item == item);
    }

    [Fact]
    public void CompleteItem_WhenAlreadyDone_Throws()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);
        var item = list.AddItem("Milk", null, Priority.Low, null, Now);
        list.CompleteItem(item.Id, Now);

        Assert.Throws<DomainException>(() => list.CompleteItem(item.Id, Now.AddMinutes(5)));
    }

    [Fact]
    public void RemoveItem_RemovesItemFromList()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);
        var item = list.AddItem("Milk", null, Priority.Low, null, Now);

        list.RemoveItem(item.Id);

        Assert.Empty(list.Items);
    }

    [Fact]
    public void RemoveItem_WithUnknownId_Throws()
    {
        var list = TodoList.Create("Groceries", "user-1", Now);

        Assert.Throws<DomainException>(() => list.RemoveItem(123));
    }
}
