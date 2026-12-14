using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.Validation;
using SufiChain.SufiPlatform.Validation.Localization;

namespace SufiChain.SufiPlatform.UI.Blazor.Components;

public sealed class SufiValidationText : ISbValidationText
{
    private readonly IStringLocalizer _localizer;

    public SufiValidationText(IStringLocalizer<SufiValidationResource> localizer)
    {
        _localizer = localizer;
    }

    public string Message(ValidationAttribute attribute, string? displayName)
    {
        var label = ValidationMessageTemplates.LocalizeDisplayName(_localizer, displayName);
        var message = ValidationMessageTemplates.Format(_localizer, attribute, label);
        return message.StartsWith('.') ? message[1..].TrimStart() : message;
    }
}
