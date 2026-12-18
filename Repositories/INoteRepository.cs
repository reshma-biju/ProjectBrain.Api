using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Repositories;

public interface INoteRepository
{
    // Retrieves Notes belonging to a Project with an optional search filter.
    Task<List<Note>> GetAllByProjectIdAsync(
        Guid projectId,
        Guid userId,
        string? search,
        CancellationToken cancellationToken);

    // Retrieves a single Note after verifying Project ownership.
    Task<Note?> GetByIdAsync(
        Guid noteId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);

    // Retrieves a tracked Note for modification operations.
    Task<Note?> GetTrackedByIdAsync(
        Guid noteId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);

    void Add(Note note);

    void Delete(Note note);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
