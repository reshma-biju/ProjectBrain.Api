using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Constants;

namespace ProjectBrain.Api.Validation;

public class AllowedProjectCategoryAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        // Let the Required attribute handle null or empty values.
        if (value is not string category || string.IsNullOrWhiteSpace(category))
        {
            return ValidationResult.Success;
        }

        // Check whether the category exists in our shared category list.
        if (ProjectCategory.All.Contains(category))
        {
            return ValidationResult.Success;
        }

        // Return a validation error if the category is not allowed.
        return new ValidationResult(
            $"Invalid category. Allowed categories are: {string.Join(", ", ProjectCategory.All)}."
        );
    }
}