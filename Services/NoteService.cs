using ProjectBrain.Api.DTOs.Notes;
using ProjectBrain.Api.Entities;
using ProjectBrain.Api.Repositories;

namespace ProjectBrain.Api.Services;

public class NoteService : INoteService
{
    private readonly INoteRepository _noteRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUser _currentUser;

    public NoteService(
        INoteRepository noteRepository,
        IProjectRepository projectRepository,
        ICurrentUser currentUser)
    {
        _noteRepository = noteRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
    }

    // Retrieves all Notes belonging to a Project with optional search.
    public async Task<List<NoteResponse>?> GetAllAsync(
        Guid projectId,
        string? search,
        CancellationToken cancellationToken)
    {
        // Get the ID of the currently logged-in user.
        var userId = _currentUser.UserId;

        // Check whether the Project exists and belongs to the current user.
        var project = await _projectRepository.GetByIdAsync(
            projectId, userId, cancellationToken);

        if (project == null)
            return null;

        // Retrieve Notes belonging to this Project.
        var notes = await _noteRepository.GetAllByProjectIdAsync(
            projectId, userId, search, cancellationToken);

        // Map the Notes into response DTOs.
        return notes.Select(n => new NoteResponse
        {
            Id = n.Id,
            ProjectId = n.ProjectId,
            Title = n.Title,
            Body = n.Body,
            CreatedAt = n.CreatedAt,
            UpdatedAt = n.UpdatedAt
        }).ToList();
    }

    // Retrieves a single Note by its ID.
    public async Task<NoteResponse?> GetByIdAsync(
        Guid projectId,
        Guid noteId,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        // Retrieve the Note only if it belongs to the specified Project
        // and the Project belongs to the current user.
        var note = await _noteRepository.GetByIdAsync(
            noteId, projectId, userId, cancellationToken);

        if (note == null)
            return null;

        return MapToNoteResponse(note);
    }

    // Creates a new Note under the specified Project.
    public async Task<NoteResponse?> CreateAsync(
        Guid projectId,
        CreateNoteRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        // Retrieve the Project as a tracked entity.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId, userId, cancellationToken);

        if (project == null)
            return null;

        // Get the current UTC timestamp once.
        var now = DateTime.UtcNow;

        // Create the Note using the request data.
        var note = new Note
        {
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Body = request.Body?.Trim() ?? string.Empty,

            CreatedAt = now,
            UpdatedAt = now
        };

        // Add the Note to the repository.
        _noteRepository.Add(note);

        // Update the parent Project using the same timestamp.
        project.UpdatedAt = now;

        // Save both changes together.
        await _noteRepository.SaveChangesAsync(cancellationToken);

        return MapToNoteResponse(note);
    }

    // Updates an existing Note.
    public async Task<NoteResponse?> UpdateAsync(
        Guid projectId,
        Guid noteId,
        UpdateNoteRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        // Retrieve the Project as a tracked entity.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId, userId, cancellationToken);

        if (project == null)
            return null;

        // Retrieve the Note as a tracked entity.
        var note = await _noteRepository.GetTrackedByIdAsync(
            noteId, projectId, userId, cancellationToken);

        if (note == null)
            return null;

        // Update all editable Note fields.
        note.Title = request.Title.Trim();
        note.Body = request.Body?.Trim() ?? string.Empty;

        // Use the same timestamp for both entities.
        var now = DateTime.UtcNow;
        note.UpdatedAt = now;
        project.UpdatedAt = now;

        // Save both changes together.
        await _noteRepository.SaveChangesAsync(cancellationToken);

        return MapToNoteResponse(note);
    }

    // Deletes an existing Note.
    public async Task<bool> DeleteAsync(
        Guid projectId,
        Guid noteId,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        // Retrieve the Project as a tracked entity.
        var project = await _projectRepository.GetTrackedByIdAsync(
            projectId, userId, cancellationToken);

        if (project == null)
            return false;

        // Retrieve the Note as a tracked entity.
        var note = await _noteRepository.GetTrackedByIdAsync(
            noteId, projectId, userId, cancellationToken);

        if (note == null)
            return false;

        // Delete the Note.
        _noteRepository.Delete(note);

        // Update the parent Project's UpdatedAt timestamp.
        project.UpdatedAt = DateTime.UtcNow;

        // Save both changes together.
        await _noteRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    // Maps a Note entity into its response DTO.
    private static NoteResponse MapToNoteResponse(Note note)
    {
        return new NoteResponse
        {
            Id = note.Id,
            ProjectId = note.ProjectId,
            Title = note.Title,
            Body = note.Body,
            CreatedAt = note.CreatedAt,
            UpdatedAt = note.UpdatedAt
        };
    }
}
