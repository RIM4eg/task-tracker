using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Comments;

namespace TaskTracker.Api.Controllers;

/// <summary>Provides endpoints for comments on tasks.</summary>
/// <param name="commentService">Application service used to read and change comments.</param>
[ApiController]
[Route("api")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class CommentsController(ICommentService commentService) : ControllerBase
{
    /// <summary>Lists comments on a task.</summary>
    /// <remarks>Returns the task's comments, oldest first.</remarks>
    /// <param name="taskId">Task identifier.</param>
    [HttpGet("tasks/{taskId:guid}/comments", Name = "ListTaskComments")]
    [ProducesResponseType(typeof(IReadOnlyList<CommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<CommentDto>>> ListByTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var comments = await commentService.ListByTaskAsync(taskId, cancellationToken);
        return Ok(comments);
    }

    /// <summary>Adds a comment to a task.</summary>
    /// <remarks>Returns the created comment and its URL in the <c>Location</c> header.</remarks>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="model">Author and text of the comment.</param>
    /// <response code="201">The comment was added.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The task or the author does not exist.</response>
    [HttpPost("tasks/{taskId:guid}/comments", Name = "AddTaskComment")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CommentDto>> Add(
        Guid taskId,
        CreateCommentModel model,
        CancellationToken cancellationToken)
    {
        var comment = await commentService.AddAsync(taskId, model, cancellationToken);
        return CreatedAtRoute("GetCommentById", new { id = comment.Id }, comment);
    }

    /// <summary>Gets a comment by ID.</summary>
    /// <remarks>Returns the comment's text, its author and the task it belongs to.</remarks>
    /// <param name="id">Comment identifier.</param>
    [HttpGet("comments/{id:guid}", Name = "GetCommentById")]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CommentDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var comment = await commentService.GetByIdAsync(id, cancellationToken);
        return comment is null ? NotFound() : Ok(comment);
    }

    /// <summary>Deletes a comment.</summary>
    /// <remarks>Comments cannot be edited; to change one, delete it and add a new comment.</remarks>
    /// <param name="id">Comment identifier.</param>
    [HttpDelete("comments/{id:guid}", Name = "DeleteComment")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await commentService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
