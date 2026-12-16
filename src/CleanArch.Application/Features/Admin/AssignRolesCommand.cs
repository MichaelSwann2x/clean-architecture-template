using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Common.Models;
using CleanArch.Domain.Common;
using FluentValidation;
using MediatR;

namespace CleanArch.Application.Features.Admin;

public sealed record AssignRolesCommand(string UserId, IReadOnlyList<string> Roles) : IRequest<UserInfo>;

public sealed class AssignRolesCommandHandler : IRequestHandler<AssignRolesCommand, UserInfo>
{
    private static readonly Dictionary<string, string> CanonicalRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Administrator"] = "Administrator",
        ["User"] = "User"
    };

    private readonly ICurrentUserService _currentUser;
    private readonly IIdentityService _identityService;

    public AssignRolesCommandHandler(ICurrentUserService currentUser, IIdentityService identityService)
    {
        _currentUser = currentUser;
        _identityService = identityService;
    }

    public async Task<UserInfo> Handle(AssignRolesCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException("Administrator access is required.");
        }

        var canonical = new List<string>();
        foreach (var role in request.Roles)
        {
            if (!CanonicalRoles.TryGetValue(role.Trim(), out var normalized))
            {
                throw new DomainException("Roles must be Administrator or User.");
            }

            if (!canonical.Contains(normalized, StringComparer.Ordinal))
            {
                canonical.Add(normalized);
            }
        }

        if (canonical.Count == 0)
        {
            throw new DomainException("At least one role is required.");
        }

        var updateResult = await _identityService.AssignRolesAsync(request.UserId, canonical);
        if (!updateResult.UserFound)
        {
            throw new NotFoundException("User", request.UserId);
        }

        if (!updateResult.Succeeded)
        {
            throw new InvalidOperationException(
                "The role update failed: " + string.Join("; ", updateResult.Errors));
        }

        var user = await _identityService.GetUserInfoAsync(request.UserId);
        if (user is null)
        {
            throw new NotFoundException("User", request.UserId);
        }

        return user;
    }
}

public sealed class AssignRolesCommandValidator : AbstractValidator<AssignRolesCommand>
{
    public static readonly IReadOnlyList<string> AllowedRoles = new[] { "Administrator", "User" };

    public AssignRolesCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Roles).NotEmpty();
        RuleForEach(x => x.Roles)
            .Must(role => AllowedRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Roles must be Administrator or User.");
    }
}
