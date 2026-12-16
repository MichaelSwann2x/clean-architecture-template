using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Common.Models;
using CleanArch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Application.UnitTests;

internal sealed class FixedDateTime : IDateTime
{
    public FixedDateTime(DateTime utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTime UtcNow { get; set; }
}

internal sealed class TestCurrentUser : ICurrentUserService
{
    public string? UserId { get; set; }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(UserId);

    public bool IsAdmin { get; set; }
}

internal sealed class FakeIdentityService : IIdentityService
{
    public List<UserInfo> Users { get; } = new();

    public AuthResult RegisterResult { get; set; } = AuthResult.Success(
        "register-token",
        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        new UserInfo("user-1", "user@example.com", "Test User", new[] { "User" }));

    public AuthResult LoginResult { get; set; } = AuthResult.Success(
        "login-token",
        new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        new UserInfo("user-1", "user@example.com", "Test User", new[] { "User" }));

    public string? LastRegisterEmail { get; private set; }

    public string? LastRegisterPassword { get; private set; }

    public string? LastRegisterDisplayName { get; private set; }

    public string? LastLoginEmail { get; private set; }

    public string? LastLoginPassword { get; private set; }

    public bool AssignRolesUserFound { get; set; } = true;

    public bool AssignRolesSucceeded { get; set; } = true;

    public List<(string UserId, IReadOnlyList<string> Roles)> AssignedRoles { get; } = new();

    public int UserCount { get; set; }

    public PagedResult<UserInfo> AllUsersResult { get; set; } = new(Array.Empty<UserInfo>(), 1, 20, 0);

    public Task<AuthResult> RegisterAsync(string email, string password, string displayName)
    {
        LastRegisterEmail = email;
        LastRegisterPassword = password;
        LastRegisterDisplayName = displayName;
        return Task.FromResult(RegisterResult);
    }

    public Task<AuthResult> LoginAsync(string email, string password)
    {
        LastLoginEmail = email;
        LastLoginPassword = password;
        return Task.FromResult(LoginResult);
    }

    public Task<IReadOnlyList<string>> GetRolesAsync(string userId)
    {
        var user = Users.FirstOrDefault(candidate => candidate.UserId == userId);
        return Task.FromResult<IReadOnlyList<string>>(user?.Roles ?? Array.Empty<string>());
    }

    public Task<IdentityRoleUpdateResult> AssignRolesAsync(string userId, IReadOnlyList<string> roles)
    {
        AssignedRoles.Add((userId, roles));

        if (!AssignRolesUserFound)
        {
            return Task.FromResult(IdentityRoleUpdateResult.NotFound());
        }

        if (!AssignRolesSucceeded)
        {
            return Task.FromResult(IdentityRoleUpdateResult.Failure(new[] { "Role update failed." }));
        }

        var index = Users.FindIndex(user => user.UserId == userId);
        if (index >= 0)
        {
            Users[index] = Users[index] with { Roles = roles.ToList() };
        }

        return Task.FromResult(IdentityRoleUpdateResult.Success());
    }

    public Task<PagedResult<UserInfo>> GetAllUsersAsync(int page, int pageSize)
    {
        return Task.FromResult(AllUsersResult);
    }

    public Task<int> GetUserCountAsync()
    {
        return Task.FromResult(UserCount);
    }

    public Task<string?> GetUserEmailAsync(string userId)
    {
        return Task.FromResult(Users.FirstOrDefault(user => user.UserId == userId)?.Email);
    }

    public Task<UserInfo?> GetUserInfoAsync(string userId)
    {
        return Task.FromResult(Users.FirstOrDefault(user => user.UserId == userId));
    }
}

internal static class TestDb
{
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("UnitTests_" + Guid.NewGuid().ToString("N"))
            .Options;

        return new ApplicationDbContext(options);
    }
}
