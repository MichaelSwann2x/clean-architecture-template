using CleanArch.Application.Common.Behaviours;
using CleanArch.Application.Features.Admin;
using CleanArch.Application.Features.Auth;
using CleanArch.Application.Features.TodoItems;
using CleanArch.Application.Features.TodoLists;
using CleanArch.Application.Features.TodoLists.Dtos;
using CleanArch.Domain.Enums;
using FluentValidation;
using FluentValidation.TestHelper;
using Xunit;

namespace CleanArch.Application.UnitTests;

public sealed class ValidatorTests
{
    [Fact]
    public void RegisterCommandValidator_WithInvalidValues_ReportsAllErrors()
    {
        var validator = new RegisterCommandValidator();

        var result = validator.TestValidate(new RegisterCommand("not-an-email", "short", "A"));

        result.ShouldHaveValidationErrorFor(command => command.Email);
        result.ShouldHaveValidationErrorFor(command => command.Password);
        result.ShouldHaveValidationErrorFor(command => command.DisplayName);
    }

    [Fact]
    public void RegisterCommandValidator_WithValidValues_HasNoErrors()
    {
        var validator = new RegisterCommandValidator();

        var result = validator.TestValidate(new RegisterCommand("jane@example.com", "Password1", "Jane Doe"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CreateTodoListCommandValidator_WithBlankTitle_Fails()
    {
        var validator = new CreateTodoListCommandValidator();

        var result = validator.TestValidate(new CreateTodoListCommand("   "));

        result.ShouldHaveValidationErrorFor(command => command.Title);
    }

    [Fact]
    public void AddTodoItemCommandValidator_WithInvalidValues_Fails()
    {
        var validator = new AddTodoItemCommandValidator();
        var command = new AddTodoItemCommand(0, string.Empty, new string('x', 1001), (Priority)9, null);

        var result = validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(item => item.ListId);
        result.ShouldHaveValidationErrorFor(item => item.Title);
        result.ShouldHaveValidationErrorFor(item => item.Notes);
        result.ShouldHaveValidationErrorFor(item => item.Priority);
    }

    [Fact]
    public void GetUsersQueryValidator_WithOutOfRangePaging_Fails()
    {
        var validator = new GetUsersQueryValidator();

        var result = validator.TestValidate(new GetUsersQuery(0, 500));

        result.ShouldHaveValidationErrorFor(query => query.Page);
        result.ShouldHaveValidationErrorFor(query => query.PageSize);
    }

    [Fact]
    public void AssignRolesCommandValidator_WithUnknownRole_Fails()
    {
        var validator = new AssignRolesCommandValidator();

        var result = validator.TestValidate(new AssignRolesCommand("user-1", new[] { "Administrator", "Owner" }));

        Assert.DoesNotContain(result.Errors, error => error.PropertyName == "Roles[0]");
        Assert.Contains(result.Errors, error => error.PropertyName == "Roles[1]");
    }

    [Fact]
    public async Task ValidationBehavior_WithInvalidRequest_ThrowsBeforeCallingNext()
    {
        var behavior = new ValidationBehavior<CreateTodoListCommand, TodoListSummaryDto>(
            new IValidator<CreateTodoListCommand>[] { new CreateTodoListCommandValidator() });
        var nextCalled = false;

        await Assert.ThrowsAsync<ValidationException>(() => behavior.Handle(
            new CreateTodoListCommand(string.Empty),
            () =>
            {
                nextCalled = true;
                return Task.FromResult(new TodoListSummaryDto(1, "title", 0, 0, DateTime.UtcNow));
            },
            CancellationToken.None));

        Assert.False(nextCalled);
    }

    [Fact]
    public async Task ValidationBehavior_WithValidRequest_CallsNext()
    {
        var behavior = new ValidationBehavior<CreateTodoListCommand, TodoListSummaryDto>(
            new IValidator<CreateTodoListCommand>[] { new CreateTodoListCommandValidator() });
        var expected = new TodoListSummaryDto(1, "title", 0, 0, DateTime.UtcNow);

        var result = await behavior.Handle(
            new CreateTodoListCommand("Valid title"),
            () => Task.FromResult(expected),
            CancellationToken.None);

        Assert.Same(expected, result);
    }
}
