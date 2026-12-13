
namespace ProjectBrain.Api.DTOs.Projects
{
    public class ProjectDetailResponse
    {
        public Guid Id { get; set; }

        public string Name { get; set; }

        public string? Description { get; set; }

        public string Category { get; set; }

        public bool IsPinned { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public int TotalItems { get; set; }

        public int CapturedCount { get; set; }

        public int BacklogCount { get; set; }

        public int InProgressCount { get; set; }

        public int CompletedCount { get; set; }

        public decimal Progress { get; set; }

        public int TotalNotes { get; set; }
    }
}
