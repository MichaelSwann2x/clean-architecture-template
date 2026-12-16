using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoLists;

public sealed record DeleteTodoListCommand(int Id) : IRequest<Unit>;

public sealed class DeleteTodoListCommandHandler : IRequestHandler<DeleteTodoListCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DeleteTodoListCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Unit> Handle(DeleteTodoListCommand request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.RequireUserId();
        var list = await _db.TodoLists
            .Include(todoList => todoList.Items)
            .FirstOrDefaultAsync(todoList => todoList.Id == request.Id, cancellationToken);

        if (list is null || list.OwnerId != ownerId)
        {
            throw new NotFoundException("Todo list", request.Id);
        }

        _db.TodoLists.Remove(list);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

public sealed class DeleteTodoListCommandValidator : AbstractValidator<DeleteTodoListCommand>
{
    public DeleteTodoListCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
