using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Validation;
namespace ProjectBrain.Api.DTOs.Projects
{
    public class CreateProjectRequest
    {
        [Required]
        [StringLength(60)]
        public string Name { get; set; }

        [StringLength(200)]
        public string? Description { get; set; }

        [Required]
        [StringLength(30)]
        [AllowedProjectCategory]
        public string Category { get; set; }
    }
}
