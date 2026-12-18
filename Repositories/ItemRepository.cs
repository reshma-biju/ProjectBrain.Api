using Microsoft.EntityFrameworkCore;
using ProjectBrain.Api.Data;
using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Repositories;

public class ItemRepository : IItemRepository
{
    private readonly AppDbContext _context;

    public ItemRepository(AppDbContext context)
    {
        _context = context;
    }

    // Retrieves Items belonging to a user's Project with optional search and filters.
    // Uses AsNoTracking because the retrieved Items are only used for reading.
    // Orders Items by creation date, newest first.
    public async Task<List<Item>> GetAllByProjectIdAsync(
        Guid projectId,
        Guid userId,
        string? search,
        string? status,
        string? type,
        CancellationToken cancellationToken)
    {
        var query = _context.Items
            .AsNoTracking()
            .Where(i =>
                i.ProjectId == projectId &&
                i.Project.UserId == userId);

        // Apply search filter when search text is provided.
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(i =>
                i.Title.Contains(search) ||
                i.Details.Contains(search));
        }

        // Apply status filter when a status is selected.
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(i => i.Status == status);
        }

        // Apply type filter when a type is selected.
        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(i => i.Type == type);
        }

        return await query
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Retrieves a single Item after verifying Project ownership.
    // Uses AsNoTracking because the Item is only needed for reading.
    // Returns null if no matching Item is found.
    public async Task<Item?> GetByIdAsync(
        Guid itemId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _context.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(i =>
                i.Id == itemId &&
                i.ProjectId == projectId &&
                i.Project.UserId == userId,
                cancellationToken);
    }

    // Retrieves a tracked Item for update, status change or delete operations.
    // Returns null if no matching Item is found.
    public async Task<Item?> GetTrackedByIdAsync(
        Guid itemId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _context.Items
            .FirstOrDefaultAsync(i =>
                i.Id == itemId &&
                i.ProjectId == projectId &&
                i.Project.UserId == userId,
                cancellationToken);
    }

    // Adds a new Item to the DbContext's Change Tracker.
    // The actual INSERT happens when SaveChangesAsync() is called.
    public void Add(Item item)
    {
        _context.Items.Add(item);
    }

    // Marks an existing tracked Item for deletion.
    // The actual DELETE happens when SaveChangesAsync() is called.
    public void Delete(Item item)
    {
        _context.Items.Remove(item);
    }

    // Persists all pending changes tracked by the DbContext.
    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
