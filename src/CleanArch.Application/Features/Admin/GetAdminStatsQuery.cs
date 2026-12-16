using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Features.Admin.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.Features.Admin;

public sealed record GetAdminStatsQuery : IRequest<AdminStatsDto>;

public sealed class GetAdminStatsQueryHandler : IRequestHandler<GetAdminStatsQuery, AdminStatsDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IIdentityService _identityService;

    public GetAdminStatsQueryHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IIdentityService identityService)
    {
        _db = db;
        _currentUser = currentUser;
        _identityService = identityService;
    }

    public async Task<AdminStatsDto> Handle(GetAdminStatsQuery request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
        {
            throw new ForbiddenAccessException("Administrator access is required.");
        }

        var userCount = await _identityService.GetUserCountAsync();
        var listCount = await _db.TodoLists.CountAsync(cancellationToken);
        var itemCount = await _db.TodoItems.CountAsync(cancellationToken);
        var completedItemCount = await _db.TodoItems.CountAsync(item => item.IsDone, cancellationToken);

        return new AdminStatsDto(userCount, listCount, itemCount, completedItemCount);
    }
}
