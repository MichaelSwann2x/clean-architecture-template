using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;

namespace CleanArch.Domain.Events;

public sealed record TodoItemCreatedEvent(TodoList TodoList, TodoItem Item) : IDomainEvent;
