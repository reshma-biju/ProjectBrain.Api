using ProjectBrain.Api.DTOs.Items;
using ProjectBrain.Api.Entities;
using ProjectBrain.Api.Repositories;

namespace ProjectBrain.Api.Services;

public class ItemService : IItemService
{
    private readonly IItemRepository _itemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUser _currentUser;

    public ItemService(
        IItemRepository itemRepository,
        IProjectRepository projectRepository,
        ICurrentUser currentUser)
    {
        _itemRepository = itemRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
    }

    // Retrieves all Items belonging to a Project with optional filters.
    public async Task<List<ItemResponse>?> GetAllAsync(
        Guid projectId,
        string? search,
        string? status,
        string? type,
        CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Verify that the Project exists and belongs to the current user.
        var project = await _projectRepository.GetByIdAsync(
            projectId,
            userId,
            cancellationToken);

        // Return null if the Project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return null;
        }

        // Retrieve this Project's Items with the optional filters.
        var items = await _itemRepository.GetAllByProjectIdAsync(
            projectId,
            userId,
            search,
            status,
            type,
            cancellationToken);

        // Map the Item entities into response DTOs.
        return items.Select(i => new ItemResponse
        {
            Id = i.Id,
            ProjectId = i.ProjectId,
            Title = i.Title,
            Type = i.Type,
            Status = i.Status,
            Details = i.Details,
            CreatedAt = i.CreatedAt,
            UpdatedAt = i.UpdatedAt
        }).ToList();
    }

    // Retrieves a single Item belonging to the specified Project and current user.
    public async Task<ItemResponse?> GetByIdAsync(
        Guid projectId,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the Item only if it belongs to the specified Project and user.
        var item = await _itemRepository.GetByIdAsync(
            itemId,
            projectId,
            userId,
            cancellationToken);

        // Return null if the Item doesn't exist or isn't accessible.
        if (item == null)
        {
            return null;
        }

        // Map the Item entity into a response DTO.
        return MapToItemResponse(item);
    }

    // Creates a new Item under the specified Project.
    public async Task<ItemResponse?> CreateAsync(
        Guid projectId,
        CreateItemRequest request,
        CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the tracked Project to verify ownership and update its timestamp.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId,
            userId,
            cancellationToken);

        // Return null if the Project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return null;
        }

        // Get the current UTC timestamp once.
        var now = DateTime.UtcNow;

        // Create the Item using the request data.
        var item = new Item
        {
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Type = request.Type!,
            Status = request.Status!,
            Details = request.Details?.Trim() ?? string.Empty,

            CreatedAt = now,
            UpdatedAt = now
        };

        // Add the Item to the repository.
        _itemRepository.Add(item);

        // Update the parent Project using the same timestamp.
        project.UpdatedAt = now;

        // Save both changes together.
        await _itemRepository.SaveChangesAsync(cancellationToken);

        return MapToItemResponse(item);
    }

    // Updates all editable fields of an existing Item.
    public async Task<ItemResponse?> UpdateAsync(
        Guid projectId,
        Guid itemId,
        UpdateItemRequest request,
        CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the tracked Project.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId,
            userId,
            cancellationToken);

        // Return null if the Project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return null;
        }

        // Retrieve the tracked Item only if it belongs to this Project and user.
        var item = await _itemRepository.GetTrackedByIdAsync(
            itemId,
            projectId,
            userId,
            cancellationToken);

        // Return null if the Item doesn't exist or doesn't belong to this Project.
        if (item == null)
        {
            return null;
        }

        // Update all editable Item properties.
        item.Title = request.Title.Trim();
        item.Type = request.Type;
        item.Status = request.Status;
        item.Details = request.Details?.Trim() ?? "";

        // Update the Item and parent Project timestamps using the same UTC value.
        var now = DateTime.UtcNow;
        item.UpdatedAt = now;
        project.UpdatedAt = now;

        // Persist both changes together.
        await _itemRepository.SaveChangesAsync(cancellationToken);

        // Return the updated Item as a response DTO.
        return MapToItemResponse(item);
    }

    // Changes only the Status of an existing Item.
    public async Task<ItemResponse?> ChangeStatusAsync(
        Guid projectId,
        Guid itemId,
        ChangeItemStatusRequest request,
        CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the tracked Project.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId,
            userId,
            cancellationToken);

        // Return null if the Project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return null;
        }

        // Retrieve the tracked Item only if it belongs to this Project and user.
        var item = await _itemRepository.GetTrackedByIdAsync(
            itemId,
            projectId,
            userId,
            cancellationToken);

        // Return null if the Item doesn't exist or doesn't belong to this Project.
        if (item == null)
        {
            return null;
        }

        // If the Item already has the requested status,
        // no changes are required.
        if (item.Status == request.Status)
        {
            return MapToItemResponse(item);
        }

        // Update only the Item's Status.
        item.Status = request.Status;

        // Update the Item and parent Project timestamps using the same UTC value.
        var now = DateTime.UtcNow;
        item.UpdatedAt = now;
        project.UpdatedAt = now;

        // Persist both changes together.
        await _itemRepository.SaveChangesAsync(cancellationToken);

        // Return the updated Item as a response DTO.
        return MapToItemResponse(item);
    }

    // Deletes an existing Item from the specified Project.
    public async Task<bool> DeleteAsync(
        Guid projectId,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        // Get the current user's ID.
        var userId = _currentUser.UserId;

        // Retrieve the tracked Project.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId,
            userId,
            cancellationToken);

        // Return false if the Project doesn't exist or isn't owned by this user.
        if (project == null)
        {
            return false;
        }

        // Retrieve the tracked Item only if it belongs to this Project and user.
        var item = await _itemRepository.GetTrackedByIdAsync(
            itemId,
            projectId,
            userId,
            cancellationToken);

        // Return false if the Item doesn't exist or doesn't belong to this Project.
        if (item == null)
        {
            return false;
        }

        // Mark the Item for deletion.
        _itemRepository.Delete(item);

        // Update the parent Project's modification timestamp.
        project.UpdatedAt = DateTime.UtcNow;

        // Persist the deletion and timestamp update together.
        await _itemRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    // Maps an Item entity into its response DTO.
    private static ItemResponse MapToItemResponse(Item item)
    {
        return new ItemResponse
        {
            Id = item.Id,
            ProjectId = item.ProjectId,
            Title = item.Title,
            Type = item.Type,
            Status = item.Status,
            Details = item.Details,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt
        };
    }
}
