using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Common.Models;
using MediatR;

namespace CleanArch.Application.Features.Auth;

public sealed record GetCurrentUserQuery : IRequest<UserInfo>;

public sealed class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, UserInfo>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IIdentityService _identityService;

    public GetCurrentUserQueryHandler(ICurrentUserService currentUser, IIdentityService identityService)
    {
        _currentUser = currentUser;
        _identityService = identityService;
    }

    public async Task<UserInfo> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.RequireUserId();
        var user = await _identityService.GetUserInfoAsync(userId);

        if (user is null)
        {
            throw new NotFoundException("User", userId);
        }

        return user;
    }
}
