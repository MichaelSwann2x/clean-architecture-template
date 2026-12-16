using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Common.Models;
using FluentValidation;
using MediatR;

namespace CleanArch.Application.Features.Admin;

public sealed record GetUsersQuery(int Page, int PageSize) : IRequest<PagedResult<UserInfo>>;

public sealed class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PagedResult<UserInfo>>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IIdentityService _identityService;

    public GetUsersQueryHandler(ICurrentUserService currentUser, IIdentityService identityService)
    {
        _currentUser = currentUser;
        _identityService = identityService;
    }

    public Task<PagedResult<UserInfo>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException("Administrator access is required.");
        }

        return _identityService.GetAllUsersAsync(request.Page, request.PageSize);
    }
}

public sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
