namespace CleanArch.Application.Common.Models;

public sealed record AuthResult(
    bool Succeeded,
    string? AccessToken,
    DateTime? ExpiresAt,
    UserInfo? User,
    IReadOnlyList<string> Errors)
{
    public static AuthResult Success(string accessToken, DateTime expiresAt, UserInfo user) =>
        new(true, accessToken, expiresAt, user, Array.Empty<string>());

    public static AuthResult Failure(params string[] errors) =>
        new(false, null, null, null, errors);
}
