using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Validation;

namespace ProjectBrain.Api.DTOs.Projects
{
    public class UpdateProjectRequest
    {
        [Required]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        [Required]
        [StringLength(30)]
        [AllowedProjectCategory]
        public string Category { get; set; } = string.Empty;
    }
}