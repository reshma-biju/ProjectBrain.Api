using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectBrain.Api.DTOs.Projects;
using ProjectBrain.Api.Services;
using ProjectBrain.Api.Validation;

namespace ProjectBrain.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    
    // GET: api/Projects
    // Supports optional search by name/description and category filtering.
    [HttpGet]
    [ProducesResponseType(typeof(List<ProjectListItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProjectListItemResponse>>> GetAll(
        [FromQuery] string? search,
        [FromQuery, AllowedProjectCategory(AllowEmpty = true)] string? category,
        CancellationToken cancellationToken)
    {
        var projects = await _projectService.GetAllAsync(
            search,
            category,
            cancellationToken
        );

        return Ok(projects);
    }
    // GET: api/Projects/{projectId}
    [HttpGet("{projectId:guid}")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailResponse>> GetById(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _projectService.GetByIdAsync(projectId,cancellationToken);

        if (project == null)
        {
            return NotFound();
        }

        return Ok(project);
    }

    // POST: api/Projects
    [HttpPost]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProjectDetailResponse>> Create(
    CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var project = await _projectService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { projectId = project.Id },
            project
        );
    }

    // PUT: api/Projects/{projectId}
    [HttpPut("{projectId:guid}")]
    [ProducesResponseType(typeof(ProjectDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailResponse>> Update(
    Guid projectId,
    UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        var project = await _projectService.UpdateAsync(projectId, request,cancellationToken);

        if (project == null)
        {
            return NotFound();
        }

        return Ok(project);
    }

    // PATCH: api/Projects/{projectId}/pin
    [HttpPatch("{projectId:guid}/pin")]
    [ProducesResponseType(typeof(UpdateProjectPinResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UpdateProjectPinResponse>> UpdatePin(
    Guid projectId,
    UpdateProjectPinRequest request, CancellationToken cancellationToken)
    {
        var result = await _projectService.UpdatePinAsync(projectId, request, cancellationToken);

        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    // DELETE: api/Projects/{projectId}
    [HttpDelete("{projectId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid projectId, CancellationToken cancellationToken)
    {
        var deleted = await _projectService.DeleteAsync(projectId, cancellationToken);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

}
