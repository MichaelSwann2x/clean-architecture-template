using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.TodoItems.Dtos;
using CleanArch.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.TodoItems;

public sealed record AddTodoItemCommand(int ListId, string Title, string? Notes, Priority Priority, DateTime? DueDate)
    : IRequest<TodoItemDto>;

public sealed class AddTodoItemCommandHandler : IRequestHandler<AddTodoItemCommand, TodoItemDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public AddTodoItemCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser, IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<TodoItemDto> Handle(AddTodoItemCommand request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.RequireUserId();
        var list = await _db.TodoLists
            .Include(todoList => todoList.Items)
            .FirstOrDefaultAsync(todoList => todoList.Id == request.ListId, cancellationToken);

        if (list is null || list.OwnerId != ownerId)
        {
            throw new NotFoundException("Todo list", request.ListId);
        }

        var item = list.AddItem(request.Title, request.Notes, request.Priority, request.DueDate, _dateTime.UtcNow);
        _db.TodoItems.Add(item);
        await _db.SaveChangesAsync(cancellationToken);

        return TodoItemDto.FromEntity(item);
    }
}

public sealed class AddTodoItemCommandValidator : AbstractValidator<AddTodoItemCommand>
{
    public AddTodoItemCommandValidator()
    {
        RuleFor(x => x.ListId).GreaterThan(0);
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(1000);
        RuleFor(x => x.Priority).IsInEnum();
    }
}
