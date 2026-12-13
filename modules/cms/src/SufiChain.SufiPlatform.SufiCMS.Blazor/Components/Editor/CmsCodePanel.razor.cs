using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

public sealed record CmsCodeValues(string Html, string? Css, string? Js);

/// <summary>Source view of a draft variant. Saving goes through the same draft pipeline (sanitizer and style guard) as inline edits.</summary>
public partial class CmsCodePanel : CMSComponentBase
{
    private readonly CmsCodeDraftBuffer _draft = new();

    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public string? Html { get; set; }
    [Parameter] public string? Css { get; set; }
    [Parameter] public string? Js { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Parameter] public bool CanEditScripts { get; set; }
    [Parameter] public bool AllowPageStyles { get; set; } = true;
    [Parameter] public bool Saving { get; set; }
    [Parameter] public EventCallback<CmsCodeValues> OnSave { get; set; }

    private bool IsDirty => _draft.IsDirty;

    protected override void OnParametersSet()
    {
        _draft.Apply(Open, Html, Css, Js);
    }

    private Task OnHtmlChanged(string value)
    {
        _draft.TryAcceptHtml(value);
        return Task.CompletedTask;
    }

    private Task OnCssChanged(string value)
    {
        _draft.TryAcceptCss(value);
        return Task.CompletedTask;
    }

    private Task OnJsChanged(string value)
    {
        _draft.TryAcceptJs(value);
        return Task.CompletedTask;
    }

    private Task OnTabChanged(string? tab)
    {
        _draft.SetTab(tab);
        return Task.CompletedTask;
    }

    private Task SaveAsync()
    {
        if (!_draft.TryCreateSave(CanEditScripts, Js, out var values))
        {
            return Task.CompletedTask;
        }

        return OnSave.InvokeAsync(values);
    }

    private Task OnDrawerOpenChanged(bool open)
    {
        if (open)
        {
            return Task.CompletedTask;
        }

        return CloseAsync();
    }

    private async Task CloseAsync()
    {
        if (IsDirty && !await Message.ConfirmAsync(L["CmsCode:DiscardConfirm"]))
        {
            return;
        }

        await OpenChanged.InvokeAsync(false);
    }
}
