using ProjectBrain.Api.DTOs.Projects;
using ProjectBrain.Api.Entities;
using ProjectBrain.Api.ReadModels;
using ProjectBrain.Api.Repositories;

namespace ProjectBrain.Api.Services;

public class ProjectService : IProjectService
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUser _currentUser;

    public ProjectService(
        IProjectRepository projectRepository,
        ICurrentUser currentUser)
    {
        _projectRepository = projectRepository;
        _currentUser = currentUser;
    }

    public async Task<List<ProjectListItemResponse>> GetAllAsync(
        string? search,
    string? category,
    CancellationToken cancellationToken)
    {
        // Get the ID of the currently logged-in user.
        var userId = _currentUser.UserId;

        // Retrieve this user's project summaries from the repository.
        var projects = await _projectRepository.GetAllByUserIdAsync(
             userId,
        search,
        category,
        cancellationToken
    );

        // Map the project summaries into response DTOs.
        return projects.Select(p => new ProjectListItemResponse
        {
            Id = p.ProjectId,
            Name = p.Name,
            Description = p.Description,
            Category = p.Category,
            IsPinned = p.IsPinned,
            UpdatedAt = p.UpdatedAt,
            TotalItems = p.TotalItems,
            Progress = p.Progress
        }).ToList();
    }

    public async Task<ProjectDetailResponse?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the project only if it belongs to the current user.
        var project = await _projectRepository.GetByIdAsync(projectId, userId,cancellationToken);

        // Return null if the project doesn't exist or doesn't belong to this user.
        if (project == null)
        {
            return null;
        }

        // Map the project summary into the detail response DTO.

        return MapToDetailResponse(project);
        /*
        return new ProjectDetailResponse
        {
            Id = project.ProjectId,
            Name = project.Name,
            Description = project.Description,
            Category = project.Category,
            IsPinned = project.IsPinned,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            TotalItems = project.TotalItems,
            CapturedCount = project.CapturedCount,
            BacklogCount = project.BacklogCount,
            InProgressCount = project.InProgressCount,
            CompletedCount = project.CompletedCount,
            Progress = project.Progress,
            TotalNotes = project.TotalNotes
        };*/
    }

    public async Task<ProjectDetailResponse> CreateAsync(
    CreateProjectRequest request, CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Create a new Project entity from the incoming request.
        var project = new Project
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? "",
            Category = request.Category!.Trim()
        };

        // Add the project to EF Core's Change Tracker.
        _projectRepository.Add(project);

        // Save the project to the database.
        await _projectRepository.SaveChangesAsync(cancellationToken);

        // Return the newly created project as a response DTO.

        return new ProjectDetailResponse
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            Category = project.Category,
            IsPinned = project.IsPinned,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            TotalItems = 0,
            CapturedCount = 0,
            BacklogCount = 0,
            InProgressCount = 0,
            CompletedCount = 0,
            Progress = 0,
            TotalNotes = 0
        };
    }

    public async Task<ProjectDetailResponse?> UpdateAsync(
    Guid projectId,
    UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the actual tracked Project entity.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId,
            userId,
            cancellationToken
        );

        // Return null if the project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return null;
        }

        // Update the permitted project properties.
        project.Name = request.Name.Trim();
        project.Description = request.Description?.Trim() ?? "";
        project.Category = request.Category.Trim();

        // Update the modification timestamp.
        project.UpdatedAt = DateTime.UtcNow;

        // Persist the changes.
        await _projectRepository.SaveChangesAsync(cancellationToken);

        // Retrieve the updated summary from the SQL View.
        var updatedProject = await _projectRepository.GetByIdAsync(
            projectId,
            userId,
            cancellationToken
        );

        if (updatedProject == null)
        {
            throw new InvalidOperationException(
       "The updated project could not be retrieved from the database."
   );
        }


        // Map the updated summary into the response DTO.
        return MapToDetailResponse(updatedProject);
        /*
        return new ProjectDetailResponse
        {
            Id = updatedProject.ProjectId,
            Name = updatedProject.Name,
            Description = updatedProject.Description,
            Category = updatedProject.Category,
            IsPinned = updatedProject.IsPinned,
            CreatedAt = updatedProject.CreatedAt,
            UpdatedAt = updatedProject.UpdatedAt,
            TotalItems = updatedProject.TotalItems,
            CapturedCount = updatedProject.CapturedCount,
            BacklogCount = updatedProject.BacklogCount,
            InProgressCount = updatedProject.InProgressCount,
            CompletedCount = updatedProject.CompletedCount,
            Progress = updatedProject.Progress,
            TotalNotes = updatedProject.TotalNotes
        };*/
    }

    public async Task<UpdateProjectPinResponse?> UpdatePinAsync(
       Guid projectId,
       UpdateProjectPinRequest request, CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the actual tracked Project entity.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId,
            userId,
            cancellationToken
        );

        // Return null if the project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return null;
        }

        // Update the pin status.
        project.IsPinned = request.IsPinned;

        // Save the changes without modifying UpdatedAt.
        await _projectRepository.SaveChangesAsync(cancellationToken);

        // Return only the updated pin information.
        return new UpdateProjectPinResponse
        {
            Id = project.Id,
            IsPinned = project.IsPinned
        };
    }

    public async Task<bool> DeleteAsync(Guid projectId, CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the actual tracked Project entity.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId,
            userId,
            cancellationToken
        );

        // Return false if the project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return false;
        }

        // Mark the project for deletion.
        _projectRepository.Delete(project);

        // Persist the deletion in the database.
        await _projectRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static ProjectDetailResponse MapToDetailResponse(
    ProjectSummary project)
    {
        return new ProjectDetailResponse
        {
            Id = project.ProjectId,
            Name = project.Name,
            Description = project.Description,
            Category = project.Category,
            IsPinned = project.IsPinned,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            TotalItems = project.TotalItems,
            CapturedCount = project.CapturedCount,
            BacklogCount = project.BacklogCount,
            InProgressCount = project.InProgressCount,
            CompletedCount = project.CompletedCount,
            Progress = project.Progress,
            TotalNotes = project.TotalNotes
        };
    }

}
