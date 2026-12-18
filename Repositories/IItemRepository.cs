using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Repositories;

public interface IItemRepository
{
    // Read operations.

    // Retrieves Items belonging to a Project with optional search,
    // status and type filters.
    Task<List<Item>> GetAllByProjectIdAsync(
        Guid projectId,
        Guid userId,
        string? search,
        string? status,
        string? type,
        CancellationToken cancellationToken);

    // Retrieves a single Item after verifying Project ownership.
    Task<Item?> GetByIdAsync(
        Guid itemId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);

    // Retrieves a tracked Item for modification operations.
    Task<Item?> GetTrackedByIdAsync(
        Guid itemId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken);

    // Write operations.

    void Add(Item item);

    void Delete(Item item);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
