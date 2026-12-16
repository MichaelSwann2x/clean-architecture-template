using CleanArch.Domain.Enums;

namespace CleanArch.Web.Models;

public sealed record RenameTodoListRequest(string Title);

public sealed record AddTodoItemRequest(string Title, string? Notes, Priority Priority, DateTime? DueDate);

public sealed record UpdateTodoItemRequest(string Title, string? Notes, Priority Priority, DateTime? DueDate);

public sealed record AssignRolesRequest(IReadOnlyList<string> Roles);
