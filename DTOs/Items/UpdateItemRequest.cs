using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Validation;

namespace ProjectBrain.Api.DTOs.Items;

public class UpdateItemRequest
{
    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [AllowedItemType]
    public string Type { get; set; } = string.Empty;

    [Required]
    [AllowedItemStatus]
    public string Status { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Details { get; set; }
}
