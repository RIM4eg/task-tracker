using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Projects;

namespace TaskTracker.Api.Controllers;

/// <summary>Provides project list, details, and management endpoints.</summary>
/// <param name="projectService">Application service used to read and change projects.</param>
[ApiController]
[Route("api/projects")]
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
    /// <param name="id">Project identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="cancellationToken">Cancels the request.</param>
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
    /// <param name="id">Project identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpDelete("{id:guid}", Name = "DeleteProject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await projectService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
