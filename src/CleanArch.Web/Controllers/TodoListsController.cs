using CleanArch.Application.Features.TodoLists;
using CleanArch.Application.Features.TodoLists.Dtos;
using CleanArch.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/todolists")]
public sealed class TodoListsController : ControllerBase
{
    private readonly ISender _sender;

    public TodoListsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TodoListSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TodoListSummaryDto>>> GetAll(CancellationToken cancellationToken)
    {
        var lists = await _sender.Send(new GetTodoListsQuery(), cancellationToken);
        return Ok(lists);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TodoListDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TodoListDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var list = await _sender.Send(new GetTodoListByIdQuery(id), cancellationToken);
        return Ok(list);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TodoListSummaryDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TodoListSummaryDto>> Create(
        CreateTodoListCommand command,
        CancellationToken cancellationToken)
    {
        var created = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TodoListSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TodoListSummaryDto>> Rename(
        int id,
        RenameTodoListRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _sender.Send(new RenameTodoListCommand(id, request.Title), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _sender.Send(new DeleteTodoListCommand(id), cancellationToken);
        return NoContent();
    }
}
