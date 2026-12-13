using Microsoft.EntityFrameworkCore;
using ProjectBrain.Api.Data;
using ProjectBrain.Api.Entities;
using ProjectBrain.Api.ReadModels;

namespace ProjectBrain.Api.Repositories;

public class ProjectRepository : IProjectRepository
{
    // Stores the AppDbContext instance received through Dependency Injection.
    // Used to access the database through EF Core.
    private readonly AppDbContext _context;

    public ProjectRepository(AppDbContext context)
    {
        _context = context;
    }

    // Retrieves all projects belonging to a specific user.
    // Orders projects by creation date, newest first.
    // ToListAsync() executes the query against the SQL View.
    // Queries the SQL View and  Retrieves project summaries belonging to a specific user.
    // Applies optional search and category filters.

    public async Task<List<ProjectSummary>> GetAllByUserIdAsync(
    Guid userId,
    string? search,
    string? category,
    CancellationToken cancellationToken)
    {
        var query = _context.ProjectSummaries
         .Where(p => p.UserId == userId);

        // Apply search filter when search text is provided.
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.Name.Contains(search) ||
                (p.Description != null && p.Description.Contains(search)));
        }

        // Apply category filter when a category is selected.
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category == category);
        }

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Retrieves a single project summary from the SQL View using ProjectId and UserId.
    // Ensures that the requested project belongs to the specified user.
    // Returns null if no matching project is found.
    // ProjectSummary is a keyless read model and is not tracked by EF Core.
    public async Task<ProjectSummary?> GetByIdAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        return await _context.ProjectSummaries
            .FirstOrDefaultAsync(p =>
                p.ProjectId == projectId &&
                p.UserId == userId,
                cancellationToken);
    }

    // Retrieves the actual Project entity for update operations.
    // Filters by both ProjectId and UserId to enforce project ownership.
    // The retrieved entity is tracked by EF Core.
    public async Task<Project?> GetTrackedByIdAsync(
        Guid projectId,
        Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Projects
            .FirstOrDefaultAsync(p =>
                p.Id == projectId &&
                p.UserId == userId,
                cancellationToken);
    }

    // Adds a new project to the DbContext's Change Tracker.
    // Its state becomes Added.
    // The actual INSERT happens when SaveChangesAsync() is called.
    public void Add(Project project)
    {
        _context.Projects.Add(project);
    }

    // Marks an existing tracked project for deletion.
    // Its state becomes Deleted.
    // The actual DELETE happens when SaveChangesAsync() is called.
    public void Delete(Project project)
    {
        _context.Projects.Remove(project);
    }

    // Persists all pending changes tracked by the DbContext.
    // Executes the required INSERT, UPDATE and DELETE operations.
    // Returns the number of entity entries written to the database.
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
