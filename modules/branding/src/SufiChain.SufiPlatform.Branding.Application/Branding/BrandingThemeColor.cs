using System.ComponentModel.DataAnnotations;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.Branding.Branding;

/// <summary>
/// Theme colours are #RGB, #RRGGBB, or #RRGGBBAA. An empty value clears the setting.
/// </summary>
public static class BrandingThemeColor
{
    public static void RejectInvalid(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value) || IsHex(value.Trim()))
        {
            return;
        }

        throw new AbpValidationException(
        [
            new ValidationResult(message, [nameof(UpdateTenantBrandingDto.ThemeColor)])
        ]);
    }

    public static bool IsHex(string value)
    {
        if (value.Length is not (4 or 7 or 9) || value[0] != '#')
        {
            return false;
        }

        for (var i = 1; i < value.Length; i++)
        {
            if (!Uri.IsHexDigit(value[i]))
            {
                return false;
            }
        }

        return true;
    }
}
