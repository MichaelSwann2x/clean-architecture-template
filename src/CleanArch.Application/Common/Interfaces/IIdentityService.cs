using CleanArch.Application.Common.Models;

namespace CleanArch.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<AuthResult> RegisterAsync(string email, string password, string displayName);

    Task<AuthResult> LoginAsync(string email, string password);

    Task<IReadOnlyList<string>> GetRolesAsync(string userId);

    Task<IdentityRoleUpdateResult> AssignRolesAsync(string userId, IReadOnlyList<string> roles);

    Task<PagedResult<UserInfo>> GetAllUsersAsync(int page, int pageSize);

    Task<int> GetUserCountAsync();

    Task<string?> GetUserEmailAsync(string userId);

    Task<UserInfo?> GetUserInfoAsync(string userId);
}
