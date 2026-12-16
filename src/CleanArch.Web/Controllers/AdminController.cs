using CleanArch.Application.Common.Models;
using CleanArch.Application.Features.Admin;
using CleanArch.Application.Features.Admin.Dtos;
using CleanArch.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Web.Controllers;

[ApiController]
[Authorize(Roles = "Administrator")]
[Route("api/admin")]
public sealed class AdminController : ControllerBase
{
    private readonly ISender _sender;

    public AdminController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("stats")]
    [ProducesResponseType(typeof(AdminStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminStatsDto>> Stats(CancellationToken cancellationToken)
    {
        var stats = await _sender.Send(new GetAdminStatsQuery(), cancellationToken);
        return Ok(stats);
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(PagedResult<UserInfo>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserInfo>>> Users(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var users = await _sender.Send(new GetUsersQuery(page, pageSize), cancellationToken);
        return Ok(users);
    }

    [HttpPut("users/{userId}/roles")]
    [ProducesResponseType(typeof(UserInfo), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserInfo>> AssignRoles(
        string userId,
        AssignRolesRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _sender.Send(new AssignRolesCommand(userId, request.Roles), cancellationToken);
        return Ok(user);
    }
}
