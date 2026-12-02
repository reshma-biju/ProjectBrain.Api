namespace ProjectBrain.Api.Entities;

public class Project
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public bool IsPinned { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;

    public ICollection<Item> Items { get; set; } = new List<Item>();

    public ICollection<Note> Notes { get; set; } = new List<Note>();
}