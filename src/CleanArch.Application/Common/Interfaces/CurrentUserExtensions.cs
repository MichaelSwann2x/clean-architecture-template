using CleanArch.Application.Common.Exceptions;

namespace CleanArch.Application.Common.Interfaces;

public static class CurrentUserExtensions
{
    public static string RequireUserId(this ICurrentUserService currentUser)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            throw new ForbiddenAccessException("Authentication is required.");
        }

        return currentUser.UserId;
    }
}
