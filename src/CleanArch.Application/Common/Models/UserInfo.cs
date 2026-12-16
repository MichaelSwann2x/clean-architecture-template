namespace CleanArch.Application.Common.Models;

public sealed record UserInfo(string UserId, string Email, string DisplayName, IReadOnlyList<string> Roles);
