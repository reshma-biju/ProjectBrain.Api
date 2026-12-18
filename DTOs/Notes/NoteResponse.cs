namespace ProjectBrain.Api.DTOs.Notes;

public class NoteResponse
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;//Notice that Body is non-nullable in the response because our database stores an empty string rather than null.

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
