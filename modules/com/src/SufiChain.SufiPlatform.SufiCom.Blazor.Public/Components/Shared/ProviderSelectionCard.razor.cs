using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Public.Components.Shared;

public partial class ProviderSelectionCard : SufiComPublicComponentBase
{
    [Parameter, EditorRequired]
    public string ProviderCode { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string DisplayName { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string Description { get; set; } = string.Empty;

    [Parameter]
    public string? LogoUrl { get; set; }

    [Parameter]
    public IReadOnlyList<string> Capabilities { get; set; } = Array.Empty<string>();

    [Parameter]
    public bool IsSelected { get; set; }

    [Parameter, EditorRequired]
    public string CapabilitiesAriaLabel { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public EventCallback<string> OnSelected { get; set; }

    protected bool LogoLoadFailed { get; set; }

    protected bool ShowLogo => !LogoLoadFailed && !string.IsNullOrWhiteSpace(LogoUrl);

    protected Dictionary<string, object> CardAttributes => new()
    {
        ["role"] = "option",
        ["aria-pressed"] = IsSelected,
        ["aria-label"] = DisplayName
    };

    protected override void OnParametersSet()
    {
        LogoLoadFailed = false;
    }

    protected virtual string GetCardClass()
    {
        return IsSelected
            ? "provider-selection-card provider-selection-card--selected"
            : "provider-selection-card";
    }

    protected virtual Task HandleClickAsync(MouseEventArgs _)
    {
        return OnSelected.InvokeAsync(ProviderCode);
    }

    protected virtual void OnLogoError()
    {
        LogoLoadFailed = true;
    }

    protected virtual string GetCapabilityLabel(string capability)
    {
        return L[$"ProviderCapability:{capability}"];
    }

    protected virtual string GetCapabilityIcon(string capability)
    {
        return capability.ToUpperInvariant() switch
        {
            "SMS" => "message-square",
            "VOICE" => "phone",
            "DELIVERYREPORT" => "chart-bar",
            "BULK" => "users",
            "PEERTOPEER" => "link",
            "TTS" => "microphone",
            "REPEAT" => "repeat",
            _ => "check"
        };
    }

    protected virtual string GetProviderFallbackIcon(string providerCode)
    {
        return providerCode.ToUpperInvariant() switch
        {
            "KAVENEGAR" => "send",
            "SMSIR" => "message-square",
            _ => "signal-alt"
        };
    }
}
