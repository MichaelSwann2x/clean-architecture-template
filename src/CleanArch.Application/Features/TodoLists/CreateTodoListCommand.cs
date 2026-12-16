using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.TodoLists.Dtos;
using CleanArch.Domain.Entities;
using FluentValidation;
using MediatR;

namespace CleanArch.Application.Features.TodoLists;

public sealed record CreateTodoListCommand(string Title) : IRequest<TodoListSummaryDto>;

public sealed class CreateTodoListCommandHandler : IRequestHandler<CreateTodoListCommand, TodoListSummaryDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public CreateTodoListCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser, IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<TodoListSummaryDto> Handle(CreateTodoListCommand request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.RequireUserId();
        var list = TodoList.Create(request.Title, ownerId, _dateTime.UtcNow);

        _db.TodoLists.Add(list);
        await _db.SaveChangesAsync(cancellationToken);

        return new TodoListSummaryDto(list.Id, list.Title, 0, 0, list.CreatedAt);
    }
}

public sealed class CreateTodoListCommandValidator : AbstractValidator<CreateTodoListCommand>
{
    public CreateTodoListCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);
    }
}
