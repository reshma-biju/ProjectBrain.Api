using System.ComponentModel.DataAnnotations;

namespace ProjectBrain.Api.DTOs.Auth;

public class RegisterRequest
{
    [Required]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;
}