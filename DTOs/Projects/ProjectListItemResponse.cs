
namespace ProjectBrain.Api.DTOs.Projects
{
    public class ProjectListItemResponse
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public bool IsPinned { get; set; }

        public DateTime UpdatedAt { get; set; }

        public int TotalItems { get; set; }

        public decimal Progress { get; set; }
    }
}
