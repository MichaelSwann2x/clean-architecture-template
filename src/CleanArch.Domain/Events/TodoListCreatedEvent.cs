using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;

namespace CleanArch.Domain.Events;

public sealed record TodoListCreatedEvent(TodoList TodoList) : IDomainEvent;
