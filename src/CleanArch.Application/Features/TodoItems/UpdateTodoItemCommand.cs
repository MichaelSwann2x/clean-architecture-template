using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.TodoItems.Dtos;
using CleanArch.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoItems;

public sealed record UpdateTodoItemCommand(int Id, string Title, string? Notes, Priority Priority, DateTime? DueDate)
    : IRequest<TodoItemDto>;

public sealed class UpdateTodoItemCommandHandler : IRequestHandler<UpdateTodoItemCommand, TodoItemDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public UpdateTodoItemCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<TodoItemDto> Handle(UpdateTodoItemCommand request, CancellationToken cancellationToken)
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

        list.UpdateItem(request.Id, request.Title, request.Notes, request.Priority, request.DueDate);
        await _db.SaveChangesAsync(cancellationToken);

        var item = list.Items.First(todoItem => todoItem.Id == request.Id);
        return TodoItemDto.FromEntity(item);
    }
}

public sealed class UpdateTodoItemCommandValidator : AbstractValidator<UpdateTodoItemCommand>
{
    public UpdateTodoItemCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(1000);
        RuleFor(x => x.Priority).IsInEnum();
    }
}
