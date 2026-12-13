using ProjectBrain.Api.Entities;
using ProjectBrain.Api.ReadModels;

namespace ProjectBrain.Api.Repositories;

public interface IProjectRepository
{
    // Read operations - query the SQL View.

    // Retrieves project summaries belonging to a user with optional search and category filters.
    Task<List<ProjectSummary>> GetAllByUserIdAsync(
        Guid userId,
        string? search,
        string? category,
        CancellationToken cancellationToken);

    Task<ProjectSummary?> GetByIdAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);

    // Retrieves the tracked Project entity for modification operations.
    Task<Project?> GetTrackedByIdAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);

    // Write operations - use the Project entity.
    void Add(Project project);

    void Delete(Project project);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
