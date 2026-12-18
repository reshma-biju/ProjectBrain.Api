using ProjectBrain.Api.Constants;
using ProjectBrain.Api.Validation;
using System.ComponentModel.DataAnnotations;

namespace ProjectBrain.Api.DTOs.Items;

public class CreateItemRequest
{
    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;
    [AllowedItemType]
    public string? Type { get; set; } = ItemType.Idea;

    [AllowedItemStatus]
    public string? Status { get; set; } = ItemStatus.Captured;

    [MaxLength(1000)]
    public string? Details { get; set; }
}
