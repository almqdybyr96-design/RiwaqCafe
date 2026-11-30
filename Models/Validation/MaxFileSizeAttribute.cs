using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;

namespace RiwaqCafe.Models.Validation;

/// <summary>Server-side check that an uploaded file is not larger than the given size.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class MaxFileSizeAttribute : ValidationAttribute
{
    public MaxFileSizeAttribute(long maxBytes)
    {
        MaxBytes = maxBytes;
    }

    public long MaxBytes { get; }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFile file)
        {
            return ValidationResult.Success;
        }

        if (file.Length > 0 && file.Length <= MaxBytes)
        {
            return ValidationResult.Success;
        }

        var megabytes = Math.Round(MaxBytes / 1024d / 1024d, 1);
        var localizer = validationContext.GetService(typeof(IStringLocalizer<SharedResource>)) as IStringLocalizer<SharedResource>;
        var message = localizer?["Val_FileSize", megabytes].Value
                      ?? $"The file must be smaller than {megabytes} MB.";
        return new ValidationResult(message, new[] { validationContext.MemberName ?? string.Empty });
    }
}
