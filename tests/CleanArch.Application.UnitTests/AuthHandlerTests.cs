using CleanArch.Application.Common.Exceptions;
using CleanArch.Application.Common.Models;
using CleanArch.Application.Features.Auth;
using Xunit;

namespace CleanArch.Application.UnitTests;

public sealed class AuthHandlerTests
{
    [Fact]
    public async Task RegisterCommand_TrimsInputAndDelegatesToIdentity()
    {
        var identity = new FakeIdentityService();
        var handler = new RegisterCommandHandler(identity);

        var result = await handler.Handle(
            new RegisterCommand("  jane@example.com ", "Password1", "  Jane  "),
            CancellationToken.None);

        Assert.Equal("jane@example.com", identity.LastRegisterEmail);
        Assert.Equal("Password1", identity.LastRegisterPassword);
        Assert.Equal("Jane", identity.LastRegisterDisplayName);
        Assert.True(result.Succeeded);
        Assert.Equal("register-token", result.AccessToken);
    }

    [Fact]
    public async Task LoginCommand_TrimsEmailAndDelegatesToIdentity()
    {
        var identity = new FakeIdentityService();
        var handler = new LoginCommandHandler(identity);

        var result = await handler.Handle(new LoginCommand(" jane@example.com ", "Password1"), CancellationToken.None);

        Assert.Equal("jane@example.com", identity.LastLoginEmail);
        Assert.Equal("Password1", identity.LastLoginPassword);
        Assert.Equal("login-token", result.AccessToken);
    }

    [Fact]
    public async Task GetCurrentUser_WhenNotAuthenticated_ThrowsForbidden()
    {
        var handler = new GetCurrentUserQueryHandler(new TestCurrentUser(), new FakeIdentityService());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(new GetCurrentUserQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsUserFromIdentity()
    {
        var identity = new FakeIdentityService();
        identity.Users.Add(new UserInfo("user-1", "jane@example.com", "Jane", new[] { "User" }));
        var handler = new GetCurrentUserQueryHandler(new TestCurrentUser { UserId = "user-1" }, identity);

        var result = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        Assert.Equal("user-1", result.UserId);
        Assert.Equal("jane@example.com", result.Email);
    }

    [Fact]
    public async Task GetCurrentUser_WhenIdentityHasNoUser_ThrowsNotFound()
    {
        var handler = new GetCurrentUserQueryHandler(new TestCurrentUser { UserId = "missing" }, new FakeIdentityService());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetCurrentUserQuery(), CancellationToken.None));
    }
}
