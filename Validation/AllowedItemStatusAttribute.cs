using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Constants;

namespace ProjectBrain.Api.Validation;

public class AllowedItemStatusAttribute : ValidationAttribute
{
     public bool AllowEmpty { get; set; } = false;
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is not string status ||
       string.IsNullOrWhiteSpace(status))
        {
            if (AllowEmpty)
                return ValidationResult.Success;

            return new ValidationResult("Status is required.");
        }

        // Check whether the status exists in our shared item status list.
        if (ItemStatus.All.Contains(status))
        {
            return ValidationResult.Success;
        }

        // Return a validation error if the status is not allowed.
        return new ValidationResult(
            $"Invalid item status. Allowed statuses are: {string.Join(", ", ItemStatus.All)}."
        );
    }
}
