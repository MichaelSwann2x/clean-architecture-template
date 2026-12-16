namespace CleanArch.Application.Features.TodoLists.Dtos;

public sealed record TodoListSummaryDto(int Id, string Title, int ItemCount, int CompletedCount, DateTime CreatedAt);
