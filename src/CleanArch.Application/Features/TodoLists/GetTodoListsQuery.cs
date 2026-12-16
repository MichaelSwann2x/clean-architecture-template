using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.TodoLists.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoLists;

public sealed record GetTodoListsQuery : IRequest<IReadOnlyList<TodoListSummaryDto>>;

public sealed class GetTodoListsQueryHandler : IRequestHandler<GetTodoListsQuery, IReadOnlyList<TodoListSummaryDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetTodoListsQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<TodoListSummaryDto>> Handle(
        GetTodoListsQuery request,
        CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.RequireUserId();

        return await _db.TodoLists
            .AsNoTracking()
            .Where(todoList => todoList.OwnerId == ownerId)
            .OrderByDescending(todoList => todoList.CreatedAt)
            .Select(todoList => new TodoListSummaryDto(
                todoList.Id,
                todoList.Title,
                todoList.Items.Count,
                todoList.Items.Count(item => item.IsDone),
                todoList.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
