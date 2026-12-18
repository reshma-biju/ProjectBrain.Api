using System.ComponentModel.DataAnnotations;

namespace ProjectBrain.Api.DTOs.Notes;

public class CreateNoteRequest
{
    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Body { get; set; }
}
