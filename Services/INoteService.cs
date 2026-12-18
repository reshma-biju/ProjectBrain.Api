using ProjectBrain.Api.DTOs.Notes;

namespace ProjectBrain.Api.Services;

public interface INoteService
{
    Task<List<NoteResponse>?> GetAllAsync(
        Guid projectId,
        string? search,
        CancellationToken cancellationToken);

    Task<NoteResponse?> GetByIdAsync(
        Guid projectId,
        Guid noteId,
        CancellationToken cancellationToken);

    Task<NoteResponse?> CreateAsync(
        Guid projectId,
        CreateNoteRequest request,
        CancellationToken cancellationToken);

    Task<NoteResponse?> UpdateAsync(
        Guid projectId,
        Guid noteId,
        UpdateNoteRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(
        Guid projectId,
        Guid noteId,
        CancellationToken cancellationToken);
}
