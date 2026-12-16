using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.TodoLists.Dtos;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoLists;

public sealed record RenameTodoListCommand(int Id, string Title) : IRequest<TodoListSummaryDto>;

public sealed class RenameTodoListCommandHandler : IRequestHandler<RenameTodoListCommand, TodoListSummaryDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public RenameTodoListCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<TodoListSummaryDto> Handle(RenameTodoListCommand request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.RequireUserId();
        var list = await _db.TodoLists
            .Include(todoList => todoList.Items)
            .FirstOrDefaultAsync(todoList => todoList.Id == request.Id, cancellationToken);

        if (list is null || list.OwnerId != ownerId)
        {
            throw new NotFoundException("Todo list", request.Id);
        }

        list.Rename(request.Title);
        await _db.SaveChangesAsync(cancellationToken);

        return new TodoListSummaryDto(
            list.Id,
            list.Title,
            list.Items.Count,
            list.Items.Count(item => item.IsDone),
            list.CreatedAt);
    }
}

public sealed class RenameTodoListCommandValidator : AbstractValidator<RenameTodoListCommand>
{
    public RenameTodoListCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);
    }
}
