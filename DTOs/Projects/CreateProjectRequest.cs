using ProjectBrain.Api.Constants;
using ProjectBrain.Api.Validation;
using System.ComponentModel.DataAnnotations;
namespace ProjectBrain.Api.DTOs.Projects
{
    public class CreateProjectRequest
    {
        [Required]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        [StringLength(30)]
        [AllowedProjectCategory]
        public string? Category { get; set; } = ProjectCategory.Other;
    }
}
