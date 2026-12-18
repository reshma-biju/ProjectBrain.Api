using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Constants;

namespace ProjectBrain.Api.Validation;

public class AllowedItemTypeAttribute : ValidationAttribute
{
    public bool AllowEmpty { get; set; } = false;
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is not string type ||
         string.IsNullOrWhiteSpace(type))
        {
            if (AllowEmpty)
                return ValidationResult.Success;

            return new ValidationResult("Type is required.");
        }

        // Check whether the type exists in our shared item type list.
        if (ItemType.All.Contains(type))
        {
            return ValidationResult.Success;
        }

        // Return a validation error if the type is not allowed.
        return new ValidationResult(
            $"Invalid item type. Allowed types are: {string.Join(", ", ItemType.All)}."
        );
    }
}
