using CleanArch.Domain.Common;
using CleanArch.Domain.Enums;
using CleanArch.Domain.Events;

namespace CleanArch.Domain.Entities;

public class TodoList : AggregateRoot
{
    private List<TodoItem> _items = new();

    private TodoList()
    {
    }

    private TodoList(string title, string ownerId, DateTime now)
    {
        Title = title;
        OwnerId = ownerId;
        CreatedAt = now;
    }

    public string Title { get; private set; } = string.Empty;

    public string OwnerId { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<TodoItem> Items => _items.AsReadOnly();

    public static TodoList Create(string title, string ownerId, DateTime now)
    {
        var normalizedTitle = NormalizeTitle(title);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            throw new DomainException("The owner id is required.");
        }

        var list = new TodoList(normalizedTitle, ownerId.Trim(), now);
        list.RaiseDomainEvent(new TodoListCreatedEvent(list));
        return list;
    }

    public void Rename(string title)
    {
        Title = NormalizeTitle(title);
    }

    public TodoItem AddItem(string title, string? notes, Priority priority, DateTime? dueDate, DateTime? now = null)
    {
        var item = TodoItem.Create(Id, title, notes, priority, dueDate, now ?? DateTime.UtcNow);
        _items.Add(item);
        RaiseDomainEvent(new TodoItemCreatedEvent(this, item));
        return item;
    }

    public void UpdateItem(int itemId, string title, string? notes, Priority priority, DateTime? dueDate)
    {
        var item = FindItem(itemId);
        item.Update(title, notes, priority, dueDate);
    }

    public void CompleteItem(int itemId, DateTime now)
    {
        var item = FindItem(itemId);
        item.MarkCompleted(now);
        RaiseDomainEvent(new TodoItemCompletedEvent(this, item));
    }

    public void RemoveItem(int itemId)
    {
        var item = FindItem(itemId);
        _items.Remove(item);
    }

    private TodoItem FindItem(int itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            throw new DomainException($"Todo item {itemId} was not found in this list.");
        }

        return item;
    }

    private static string NormalizeTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("The list title is required.");
        }

        var trimmed = title.Trim();
        if (trimmed.Length > 200)
        {
            throw new DomainException("The list title must be 200 characters or fewer.");
        }

        return trimmed;
    }
}
