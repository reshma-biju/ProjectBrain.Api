using ProjectBrain.Api.DTOs.Items;

namespace ProjectBrain.Api.Services;

public interface IItemService
{
    Task<List<ItemResponse>?> GetAllAsync(
        Guid projectId,
        string? search,
        string? status,
        string? type,
        CancellationToken cancellationToken);

    Task<ItemResponse?> GetByIdAsync(
        Guid projectId,
        Guid itemId,
        CancellationToken cancellationToken);

    Task<ItemResponse?> CreateAsync(
        Guid projectId,
        CreateItemRequest request,
        CancellationToken cancellationToken);

    Task<ItemResponse?> UpdateAsync(
        Guid projectId,
        Guid itemId,
        UpdateItemRequest request,
        CancellationToken cancellationToken);

    Task<ItemResponse?> ChangeStatusAsync(
        Guid projectId,
        Guid itemId,
        ChangeItemStatusRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(
        Guid projectId,
        Guid itemId,
        CancellationToken cancellationToken);
}
