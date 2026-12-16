using CleanArch.Domain.Entities;
using CleanArch.Domain.Enums;

namespace CleanArch.Application.Features.TodoItems.Dtos;

public sealed record TodoItemDto(
    int Id,
    int TodoListId,
    string Title,
    string? Notes,
    Priority Priority,
    DateTime? DueDate,
    bool IsDone,
    DateTime CreatedAt,
    DateTime? CompletedAt)
{
    public static TodoItemDto FromEntity(TodoItem item) =>
        new(
            item.Id,
            item.TodoListId,
            item.Title,
            item.Notes,
            item.Priority,
            item.DueDate,
            item.IsDone,
            item.CreatedAt,
            item.CompletedAt);
}
