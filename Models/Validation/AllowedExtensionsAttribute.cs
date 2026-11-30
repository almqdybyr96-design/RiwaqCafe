using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;

namespace RiwaqCafe.Models.Validation;

/// <summary>
/// Server-side check that an uploaded file has one of the allowed extensions.
/// The message is localized directly from SharedResource.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class AllowedExtensionsAttribute : ValidationAttribute
{
    private readonly string[] _extensions;

    public AllowedExtensionsAttribute(string extensions)
    {
        _extensions = extensions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(e => e.StartsWith('.') ? e.ToLowerInvariant() : "." + e.ToLowerInvariant())
            .ToArray();
    }

    public string ExtensionsText => string.Join(", ", _extensions);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFile file)
        {
            return ValidationResult.Success;
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (_extensions.Contains(extension))
        {
            return ValidationResult.Success;
        }

        var localizer = validationContext.GetService(typeof(IStringLocalizer<SharedResource>)) as IStringLocalizer<SharedResource>;
        var message = localizer?["Val_FileExtension", ExtensionsText].Value
                      ?? $"Allowed file types: {ExtensionsText}";
        return new ValidationResult(message, new[] { validationContext.MemberName ?? string.Empty });
    }
}
