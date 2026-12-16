using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.TodoLists.Dtos;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoLists;

public sealed record GetTodoListByIdQuery(int Id) : IRequest<TodoListDetailDto>;

public sealed class GetTodoListByIdQueryHandler : IRequestHandler<GetTodoListByIdQuery, TodoListDetailDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetTodoListByIdQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<TodoListDetailDto> Handle(GetTodoListByIdQuery request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.RequireUserId();
        var list = await _db.TodoLists
            .AsNoTracking()
            .Include(todoList => todoList.Items)
            .FirstOrDefaultAsync(todoList => todoList.Id == request.Id, cancellationToken);

        if (list is null || list.OwnerId != ownerId)
        {
            throw new NotFoundException("Todo list", request.Id);
        }

        return TodoListDetailDto.FromEntity(list);
    }
}

public sealed class GetTodoListByIdQueryValidator : AbstractValidator<GetTodoListByIdQuery>
{
    public GetTodoListByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
