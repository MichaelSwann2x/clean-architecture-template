using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.TodoItems.Dtos;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoItems;

public sealed record CompleteTodoItemCommand(int Id) : IRequest<TodoItemDto>;

public sealed class CompleteTodoItemCommandHandler : IRequestHandler<CompleteTodoItemCommand, TodoItemDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public CompleteTodoItemCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser, IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<TodoItemDto> Handle(CompleteTodoItemCommand request, CancellationToken cancellationToken)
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

        list.CompleteItem(request.Id, _dateTime.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        var item = list.Items.First(todoItem => todoItem.Id == request.Id);
        return TodoItemDto.FromEntity(item);
    }
}

public sealed class CompleteTodoItemCommandValidator : AbstractValidator<CompleteTodoItemCommand>
{
    public CompleteTodoItemCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
