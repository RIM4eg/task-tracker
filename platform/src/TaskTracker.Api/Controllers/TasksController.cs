using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Tasks;

namespace TaskTracker.Api.Controllers;

/// <summary>Provides task management endpoints, including assignment and status changes.</summary>
/// <param name="taskService">Application service used to read and change tasks.</param>
[ApiController]
[Route("api")]
public sealed class TasksController(ITaskService taskService) : ControllerBase
{
    /// <summary>Lists tasks in a project.</summary>
    /// <remarks>Returns the project's tasks ordered by deadline (tasks without one last), then by title.</remarks>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("projects/{projectId:guid}/tasks", Name = "ListProjectTasks")]
    [ProducesResponseType(typeof(IReadOnlyList<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<TaskDto>>> ListByProject(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var tasks = await taskService.ListByProjectAsync(projectId, cancellationToken);
        return Ok(tasks);
    }

    /// <summary>Creates a task in a project.</summary>
    /// <remarks>Returns the created task and its URL in the <c>Location</c> header.</remarks>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="model">Values for the new task.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <response code="201">The task was created.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The project does not exist.</response>
    /// <response code="409">The assignee does not work in the project.</response>
    [HttpPost("projects/{projectId:guid}/tasks", Name = "CreateTask")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<TaskDto>> Create(
        Guid projectId,
        CreateTaskModel model,
        CancellationToken cancellationToken)
    {
        var task = await taskService.CreateAsync(projectId, model, cancellationToken);
        return CreatedAtRoute("GetTaskById", new { id = task.Id }, task);
    }

    /// <summary>Gets a task by ID.</summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("tasks/{id:guid}", Name = "GetTaskById")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TaskDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var task = await taskService.GetByIdAsync(id, cancellationToken);
        return task is null ? NotFound() : Ok(task);
    }

    /// <summary>Updates a task.</summary>
    /// <remarks>
    /// Replaces the task's title, description, status, assignee, and deadline. Use it to change the status or
    /// reassign the task. Omitted optional values are cleared, and an omitted status becomes <c>Todo</c>.
    /// </remarks>
    /// <param name="id">Task identifier.</param>
    /// <param name="model">Replacement values for the task.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <response code="200">The task was updated.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The task does not exist.</response>
    /// <response code="409">The assignee does not work in the task's project.</response>
    [HttpPut("tasks/{id:guid}", Name = "UpdateTask")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<TaskDto>> Update(Guid id, UpdateTaskModel model, CancellationToken cancellationToken)
    {
        var task = await taskService.UpdateAsync(id, model, cancellationToken);
        return task is null ? NotFound() : Ok(task);
    }

    /// <summary>Deletes a task.</summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpDelete("tasks/{id:guid}", Name = "DeleteTask")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await taskService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
