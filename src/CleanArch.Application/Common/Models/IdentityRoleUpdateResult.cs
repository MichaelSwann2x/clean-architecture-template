namespace CleanArch.Application.Common.Models;

public sealed record IdentityRoleUpdateResult(bool UserFound, bool Succeeded, IReadOnlyList<string> Errors)
{
    public static IdentityRoleUpdateResult NotFound() => new(false, false, Array.Empty<string>());

    public static IdentityRoleUpdateResult Success() => new(true, true, Array.Empty<string>());

    public static IdentityRoleUpdateResult Failure(IEnumerable<string> errors) =>
        new(true, false, errors.ToArray());
}
