using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoItems;

public sealed record DeleteTodoItemCommand(int Id) : IRequest<Unit>;

public sealed class DeleteTodoItemCommandHandler : IRequestHandler<DeleteTodoItemCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DeleteTodoItemCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Unit> Handle(DeleteTodoItemCommand request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.RequireUserId();
        var list = await _db.TodoLists
            .Include(todoList => todoList.Items)
            .FirstOrDefaultAsync(
                todoList => todoList.OwnerId == ownerId && todoList.Items.Any(item => item.Id == request.Id),
                cancellationToken);

        if (list is null)
        {
            throw new NotFoundException("Todo item", request.Id);
        }

        list.RemoveItem(request.Id);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

public sealed class DeleteTodoItemCommandValidator : AbstractValidator<DeleteTodoItemCommand>
{
    public DeleteTodoItemCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
