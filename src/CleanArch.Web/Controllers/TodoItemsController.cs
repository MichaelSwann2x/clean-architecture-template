using CleanArch.Application.Features.TodoItems;
using CleanArch.Application.Features.TodoItems.Dtos;
using CleanArch.Web.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Web.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class TodoItemsController : ControllerBase
{
    private readonly ISender _sender;

    public TodoItemsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("todolists/{listId:int}/items")]
    [ProducesResponseType(typeof(TodoItemDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TodoItemDto>> Add(
        int listId,
        AddTodoItemRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AddTodoItemCommand(listId, request.Title, request.Notes, request.Priority, request.DueDate);
        var item = await _sender.Send(command, cancellationToken);
        return Created($"/api/todoitems/{item.Id}", item);
    }

    [HttpPut("todoitems/{id:int}")]
    [ProducesResponseType(typeof(TodoItemDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TodoItemDto>> Update(
        int id,
        UpdateTodoItemRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTodoItemCommand(id, request.Title, request.Notes, request.Priority, request.DueDate);
        var item = await _sender.Send(command, cancellationToken);
        return Ok(item);
    }

    [HttpPost("todoitems/{id:int}/complete")]
    [ProducesResponseType(typeof(TodoItemDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TodoItemDto>> Complete(int id, CancellationToken cancellationToken)
    {
        var item = await _sender.Send(new CompleteTodoItemCommand(id), cancellationToken);
        return Ok(item);
    }

    [HttpDelete("todoitems/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _sender.Send(new DeleteTodoItemCommand(id), cancellationToken);
        return NoContent();
    }
}
