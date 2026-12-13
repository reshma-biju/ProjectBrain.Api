
namespace ProjectBrain.Api.DTOs.Projects
{
    public class ProjectListItemResponse
    {
        public Guid Id { get; set; }

        public string Name { get; set; }

        public string? Description { get; set; }

        public string Category { get; set; }

        public bool IsPinned { get; set; }

        public DateTime UpdatedAt { get; set; }

        public int TotalItems { get; set; }

        public decimal Progress { get; set; }
    }
}
