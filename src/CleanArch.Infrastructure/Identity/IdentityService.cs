using CleanArch.Application.Common.Interfaces;
using CleanArch.Application.Common.Models;
using CleanArch.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Infrastructure.Identity;

public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _tokenService;
    private readonly ApplicationDbContext _db;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService tokenService,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _db = db;
    }

    public async Task<AuthResult> RegisterAsync(string email, string password, string displayName)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            return AuthResult.Failure(createResult.Errors.Select(error => error.Description).ToArray());
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return AuthResult.Failure(roleResult.Errors.Select(error => error.Description).ToArray());
        }

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAt) = _tokenService.CreateToken(user, roles);

        return AuthResult.Success(
            token,
            expiresAt,
            new UserInfo(user.Id, user.Email ?? email, user.DisplayName, roles.ToList()));
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return AuthResult.Failure("Invalid email or password.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, password);
        if (!passwordValid)
        {
            return AuthResult.Failure("Invalid email or password.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAt) = _tokenService.CreateToken(user, roles);

        return AuthResult.Success(
            token,
            expiresAt,
            new UserInfo(user.Id, user.Email ?? email, user.DisplayName, roles.ToList()));
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Array.Empty<string>();
        }

        var roles = await _userManager.GetRolesAsync(user);
        return roles.ToList();
    }

    public async Task<IdentityRoleUpdateResult> AssignRolesAsync(string userId, IReadOnlyList<string> roles)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return IdentityRoleUpdateResult.NotFound();
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToRemove = currentRoles.Except(roles, StringComparer.Ordinal).ToArray();
        if (rolesToRemove.Length > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                return IdentityRoleUpdateResult.Failure(removeResult.Errors.Select(error => error.Description));
            }
        }

        var rolesToAdd = roles.Except(currentRoles, StringComparer.Ordinal).ToArray();
        if (rolesToAdd.Length > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);
            if (!addResult.Succeeded)
            {
                return IdentityRoleUpdateResult.Failure(addResult.Errors.Select(error => error.Description));
            }
        }

        return IdentityRoleUpdateResult.Success();
    }

    public async Task<PagedResult<UserInfo>> GetAllUsersAsync(int page, int pageSize)
    {
        var query = _userManager.Users.AsNoTracking().OrderBy(user => user.Email);
        var totalCount = await query.CountAsync();
        var users = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var userIds = users.Select(user => user.Id).ToList();
        var roleRows = await (
                from userRole in _db.UserRoles
                join role in _db.Roles on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new { userRole.UserId, RoleName = role.Name })
            .ToListAsync();

        var rolesByUser = roleRows
            .GroupBy(row => row.UserId)
            .ToDictionary(group => group.Key, group => group.Select(row => row.RoleName ?? string.Empty).ToList());

        var items = users
            .Select(user => new UserInfo(
                user.Id,
                user.Email ?? string.Empty,
                user.DisplayName,
                rolesByUser.TryGetValue(user.Id, out var userRoles) ? userRoles : new List<string>()))
            .ToList();

        return new PagedResult<UserInfo>(items, page, pageSize, totalCount);
    }

    public Task<int> GetUserCountAsync()
    {
        return _userManager.Users.CountAsync();
    }

    public async Task<string?> GetUserEmailAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user?.Email;
    }

    public async Task<UserInfo?> GetUserInfoAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new UserInfo(user.Id, user.Email ?? string.Empty, user.DisplayName, roles.ToList());
    }
}
