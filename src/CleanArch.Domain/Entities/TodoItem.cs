using CleanArch.Domain.Common;
using CleanArch.Domain.Enums;

namespace CleanArch.Domain.Entities;

public class TodoItem : Entity
{
    private TodoItem()
    {
    }

    private TodoItem(int todoListId, string title, string? notes, Priority priority, DateTime? dueDate, DateTime createdAt)
    {
        TodoListId = todoListId;
        Title = title;
        Notes = notes;
        Priority = priority;
        DueDate = dueDate;
        CreatedAt = createdAt;
        IsDone = false;
    }

    public int TodoListId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Notes { get; private set; }

    public Priority Priority { get; private set; }

    public DateTime? DueDate { get; private set; }

    public bool IsDone { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    internal static TodoItem Create(int todoListId, string title, string? notes, Priority priority, DateTime? dueDate, DateTime createdAt)
    {
        var normalizedTitle = NormalizeTitle(title);
        var normalizedNotes = NormalizeNotes(notes);
        ValidatePriority(priority);

        return new TodoItem(todoListId, normalizedTitle, normalizedNotes, priority, dueDate, createdAt);
    }

    internal void Update(string title, string? notes, Priority priority, DateTime? dueDate)
    {
        Title = NormalizeTitle(title);
        Notes = NormalizeNotes(notes);
        ValidatePriority(priority);
        Priority = priority;
        DueDate = dueDate;
    }

    internal void MarkCompleted(DateTime now)
    {
        if (IsDone)
        {
            throw new DomainException("This todo item is already completed.");
        }

        IsDone = true;
        CompletedAt = now;
    }

    private static string NormalizeTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("The todo item title is required.");
        }

        var trimmed = title.Trim();
        if (trimmed.Length > 200)
        {
            throw new DomainException("The todo item title must be 200 characters or fewer.");
        }

        return trimmed;
    }

    private static string? NormalizeNotes(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            return null;
        }

        var trimmed = notes.Trim();
        if (trimmed.Length > 1000)
        {
            throw new DomainException("The todo item notes must be 1000 characters or fewer.");
        }

        return trimmed;
    }

    private static void ValidatePriority(Priority priority)
    {
        if (!Enum.IsDefined(typeof(Priority), priority))
        {
            throw new DomainException("The priority value is not valid.");
        }
    }
}
