using CleanArch.Application.Features.TodoItems.Dtos;
using CleanArch.Domain.Entities;

namespace CleanArch.Application.Features.TodoLists.Dtos;

public sealed record TodoListDetailDto(int Id, string Title, DateTime CreatedAt, IReadOnlyList<TodoItemDto> Items)
{
    public static TodoListDetailDto FromEntity(TodoList list) =>
        new(
            list.Id,
            list.Title,
            list.CreatedAt,
            list.Items.OrderBy(item => item.Id).Select(TodoItemDto.FromEntity).ToList());
}
