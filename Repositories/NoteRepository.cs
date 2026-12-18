using Microsoft.EntityFrameworkCore;
using ProjectBrain.Api.Data;
using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Repositories;

public class NoteRepository : INoteRepository
{
    private readonly AppDbContext _context;

    public NoteRepository(AppDbContext context)
    {
        _context = context;
    }

    // Retrieves Notes belonging to a Project with an optional search filter.
    public async Task<List<Note>> GetAllByProjectIdAsync(
        Guid projectId,
        Guid userId,
        string? search,
        CancellationToken cancellationToken)
    {
        var query = _context.Notes
            .AsNoTracking()
            .Where(n =>
                n.ProjectId == projectId &&
                n.Project.UserId == userId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(n =>
                n.Title.Contains(search) ||
                n.Body.Contains(search));
        }

        return await query
            .OrderByDescending(n => n.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    // Retrieves a single Note after verifying Project ownership.
    public async Task<Note?> GetByIdAsync(
        Guid noteId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _context.Notes
            .AsNoTracking()
            .FirstOrDefaultAsync(n =>
                n.Id == noteId &&
                n.ProjectId == projectId &&
                n.Project.UserId == userId,
                cancellationToken);
    }

    // Retrieves a tracked Note for modification operations.
    public async Task<Note?> GetTrackedByIdAsync(
        Guid noteId,
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await _context.Notes
            .FirstOrDefaultAsync(n =>
                n.Id == noteId &&
                n.ProjectId == projectId &&
                n.Project.UserId == userId,
                cancellationToken);
    }

    // Marks a new Note for insertion.
    public void Add(Note note)
    {
        _context.Notes.Add(note);
    }

    // Marks an existing Note for deletion.
    public void Delete(Note note)
    {
        _context.Notes.Remove(note);
    }

    // Saves all pending changes to the database.
    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
