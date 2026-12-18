using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Validation;

namespace ProjectBrain.Api.DTOs.Items;

public class ChangeItemStatusRequest
{
    [Required]
    [AllowedItemStatus]
    public string Status { get; set; } = string.Empty;
}
