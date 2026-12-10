using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Users;

namespace TaskTracker.Api.Controllers;

/// <summary>Provides user creation and lookup endpoints for project workflows.</summary>
/// <param name="userService">Application service used to create and retrieve users.</param>
[ApiController]
[Route("api/users")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    private readonly IUserService _userService = userService;

    /// <summary>Creates a user.</summary>
    /// <remarks>
    /// The display name is trimmed and the email is stored in lower case. Emails are unique regardless of letter case:
    /// creating a second user with the same email returns 409.
    /// </remarks>
    /// <param name="creationModel">Values for the new user.</param>
    [HttpPost(Name = "CreateUser")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(CreateUserModel creationModel, CancellationToken cancellationToken)
    {
        var user = await _userService.CreateAsync(creationModel, cancellationToken);
        return CreatedAtRoute("GetUserById", new { id = user.Id }, user);
    }

    /// <summary>Lists users available for project workflows.</summary>
    /// <remarks>Returns users ordered by display name.</remarks>
    [HttpGet(Name = "ListUsers")]
    [ProducesResponseType(typeof(IReadOnlyList<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> List(CancellationToken cancellationToken)
    {
        var users = await _userService.ListAsync(cancellationToken);
        return Ok(users);
    }

    /// <summary>Gets a user by ID.</summary>
    /// <remarks>Returns profile information used to assign users to project work.</remarks>
    [HttpGet("{id:guid}", Name = "GetUserById")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await _userService.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return Ok(user);
    }

    /// <summary>Lists projects of a user.</summary>
    /// <remarks>Returns the projects the user works in, ordered by name.</remarks>
    /// <param name="id">User identifier.</param>
    [HttpGet("{id:guid}/projects", Name = "ListUserProjects")]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> ListProjects(Guid id, CancellationToken cancellationToken)
    {
        var projects = await _userService.ListProjectsAsync(id, cancellationToken);
        return Ok(projects);
    }
}
