using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectBrain.Api.DTOs.Notes;
using ProjectBrain.Api.Services;

namespace ProjectBrain.Api.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/notes")]
[Authorize]
public class NotesController : ControllerBase
{
    private readonly INoteService _noteService;

    public NotesController(INoteService noteService)
    {
        _noteService = noteService;
    }

    // GET: api/projects/{projectId}/notes
    // Supports optional search by title and body.
    [HttpGet]
    [ProducesResponseType(typeof(List<NoteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<NoteResponse>>> GetAll(
        Guid projectId,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var notes = await _noteService.GetAllAsync(
            projectId,
            search,
            cancellationToken
        );

        if (notes == null)
        {
            return NotFound();
        }

        return Ok(notes);
    }

    // GET: api/projects/{projectId}/notes/{noteId}
    [HttpGet("{noteId:guid}")]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteResponse>> GetById(
        Guid projectId,
        Guid noteId,
        CancellationToken cancellationToken)
    {
        var note = await _noteService.GetByIdAsync(
            projectId,
            noteId,
            cancellationToken
        );

        if (note == null)
        {
            return NotFound();
        }

        return Ok(note);
    }

    // POST: api/projects/{projectId}/notes
    [HttpPost]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteResponse>> Create(
        Guid projectId,
        CreateNoteRequest request,
        CancellationToken cancellationToken)
    {
        var note = await _noteService.CreateAsync(
            projectId,
            request,
            cancellationToken
        );

        if (note == null)
        {
            return NotFound();
        }

        return CreatedAtAction(
            nameof(GetById),
            new { projectId = projectId, noteId = note.Id },
            note
        );
    }

    // PUT: api/projects/{projectId}/notes/{noteId}
    [HttpPut("{noteId:guid}")]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteResponse>> Update(
        Guid projectId,
        Guid noteId,
        UpdateNoteRequest request,
        CancellationToken cancellationToken)
    {
        var note = await _noteService.UpdateAsync(
            projectId,
            noteId,
            request,
            cancellationToken
        );

        if (note == null)
        {
            return NotFound();
        }

        return Ok(note);
    }

    // DELETE: api/projects/{projectId}/notes/{noteId}
    [HttpDelete("{noteId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid projectId,
        Guid noteId,
        CancellationToken cancellationToken)
    {
        var deleted = await _noteService.DeleteAsync(
            projectId,
            noteId,
            cancellationToken
        );

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
