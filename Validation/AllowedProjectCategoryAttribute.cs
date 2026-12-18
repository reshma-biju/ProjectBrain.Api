using System.ComponentModel.DataAnnotations;
using ProjectBrain.Api.Constants;

namespace ProjectBrain.Api.Validation;

public class AllowedProjectCategoryAttribute : ValidationAttribute
{
    public bool AllowEmpty { get; set; } = false;
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is not string category ||
       string.IsNullOrWhiteSpace(category))
        {
            if (AllowEmpty)
                return ValidationResult.Success;

            return new ValidationResult("Category is required.");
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