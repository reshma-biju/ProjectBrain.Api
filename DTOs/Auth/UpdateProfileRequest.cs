using System.ComponentModel.DataAnnotations;

namespace ProjectBrain.Api.DTOs.Auth;

public class UpdateProfileRequest
{
    [Required]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;
}