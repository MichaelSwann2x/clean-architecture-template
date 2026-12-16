using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;

namespace CleanArch.Domain.Events;

public sealed record TodoItemCompletedEvent(TodoList TodoList, TodoItem Item) : IDomainEvent;
