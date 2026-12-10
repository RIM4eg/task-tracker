using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Users;

namespace TaskTracker.Api.Controllers;

/// <summary>Provides project list, details, management, and membership endpoints.</summary>
/// <param name="projectService">Application service used to read and change projects.</param>
[ApiController]
[Route("api/projects")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class ProjectsController(IProjectService projectService) : ControllerBase
{
    /// <summary>Lists projects.</summary>
    /// <remarks>Returns all projects ordered by name.</remarks>
    [HttpGet(Name = "ListProjects")]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> List(CancellationToken cancellationToken)
    {
        var projects = await projectService.ListAsync(cancellationToken);
        return Ok(projects);
    }

    /// <summary>Gets a project by ID.</summary>
    /// <remarks>
    /// Returns the project's name and description. List its members with <c>GET /api/projects/{id}/users</c> and its tasks
    /// with <c>GET /api/projects/{projectId}/tasks</c>.
    /// </remarks>
    /// <param name="id">Project identifier.</param>
    [HttpGet("{id:guid}", Name = "GetProjectById")]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProjectDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var project = await projectService.GetByIdAsync(id, cancellationToken);
        return project is null ? NotFound() : Ok(project);
    }

    /// <summary>Creates a project.</summary>
    /// <remarks>Returns the created project and its URL in the <c>Location</c> header.</remarks>
    /// <param name="model">Values for the new project.</param>
    [HttpPost(Name = "CreateProject")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectModel model, CancellationToken cancellationToken)
    {
        var project = await projectService.CreateAsync(model, cancellationToken);
        return CreatedAtRoute("GetProjectById", new { id = project.Id }, project);
    }

    /// <summary>Updates a project.</summary>
    /// <remarks>Replaces the project's name and description. An omitted description clears it.</remarks>
    /// <param name="id">Project identifier.</param>
    /// <param name="model">Replacement values for the project.</param>
    [HttpPut("{id:guid}", Name = "UpdateProject")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProjectDto>> Update(
        Guid id,
        UpdateProjectModel model,
        CancellationToken cancellationToken)
    {
        var project = await projectService.UpdateAsync(id, model, cancellationToken);
        return project is null ? NotFound() : Ok(project);
    }

    /// <summary>Deletes a project.</summary>
    /// <remarks>
    /// Also deletes the project's tasks with their comments and attachments, including the stored files, and its
    /// memberships. Users themselves are kept.
    /// </remarks>
    /// <param name="id">Project identifier.</param>
    [HttpDelete("{id:guid}", Name = "DeleteProject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await projectService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    /// <summary>Lists users in a project.</summary>
    /// <remarks>Returns the users who work in the project, ordered by display name.</remarks>
    /// <param name="id">Project identifier.</param>
    [HttpGet("{id:guid}/users", Name = "ListProjectUsers")]
    [ProducesResponseType(typeof(IReadOnlyList<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> ListUsers(Guid id, CancellationToken cancellationToken)
    {
        var users = await projectService.ListUsersAsync(id, cancellationToken);
        return Ok(users);
    }

    /// <summary>Adds a user to a project.</summary>
    /// <remarks>Adding a user who is already a member succeeds without changes.</remarks>
    /// <param name="id">Project identifier.</param>
    /// <param name="userId">Identifier of the user to add.</param>
    /// <response code="204">The user works in the project.</response>
    /// <response code="404">The project or the user does not exist.</response>
    [HttpPut("{id:guid}/users/{userId:guid}", Name = "AddProjectUser")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> AddUser(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await projectService.AddUserAsync(id, userId, cancellationToken);
        return NoContent();
    }

    /// <summary>Removes a user from a project.</summary>
    /// <remarks>The user's tasks in this project become unassigned. The user account is kept.</remarks>
    /// <param name="id">Project identifier.</param>
    /// <param name="userId">Identifier of the user to remove.</param>
    /// <response code="204">The user was removed from the project.</response>
    /// <response code="404">The project does not exist or the user is not its member.</response>
    [HttpDelete("{id:guid}/users/{userId:guid}", Name = "RemoveProjectUser")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> RemoveUser(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await projectService.RemoveUserAsync(id, userId, cancellationToken);
        return NoContent();
    }
}
