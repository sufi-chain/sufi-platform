using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

public enum CmsPreviewDevice
{
    Desktop,
    Tablet,
    Mobile
}

/// <summary>Message posted by <c>cms-inline-edit.js</c> from inside the preview iframe.</summary>
public sealed class CmsEditorMessage
{
    public const string Ready = "cms:ready";
    public const string Select = "cms:select";
    public const string Text = "cms:text";
    public const string Image = "cms:image";
    public const string Section = "cms:section";
    public const string Insert = "cms:insert";
    public const string SaveTemplate = "cms:save-template";
    public const string Ask = "cms:ask";

    public string Type { get; set; } = string.Empty;
    public string? SectionId { get; set; }
    public string? ElementId { get; set; }
    public string? AfterSectionId { get; set; }
    public string? Action { get; set; }
    public string? Html { get; set; }
    public string? OuterHtml { get; set; }
    public string? Src { get; set; }
    public string? Alt { get; set; }
    public bool HtmlOmitted { get; set; }
    public bool OuterHtmlOmitted { get; set; }
    public bool SrcOmitted { get; set; }
}

/// <summary>
/// Device-framed draft preview. With <see cref="Editable"/> the frame loads the inline-edit bridge and every
/// interaction is raised through <see cref="OnMessage"/>; the host saves through the inline-edit API.
/// </summary>
public partial class CmsPreviewStage : CMSComponentBase, IAsyncDisposable
{
    private const string ModulePath = "./_content/SufiChain.SufiPlatform.SufiCMS.Blazor/cms-editor.js";
    private const int MaxMessageTextLength = 64 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;

    [Parameter, EditorRequired] public Guid PageId { get; set; }
    [Parameter] public string? Culture { get; set; }
    [Parameter] public CmsPreviewDevice Device { get; set; } = CmsPreviewDevice.Desktop;
    [Parameter] public bool Editable { get; set; }
    [Parameter] public bool Compact { get; set; }
    [Parameter] public EventCallback<CmsEditorMessage> OnMessage { get; set; }
    [Parameter] public string? Class { get; set; }

    private ElementReference _frame;
    private IJSObjectReference? _module;
    private DotNetObjectReference<CmsPreviewStage>? _selfReference;
    private string? _attachedUrl;
    private CmsPreviewOverride? _review;
    private bool _reviewActive;

    protected string PreviewUrl => CmsUrls.Preview(
        PageId,
        Culture,
        Editable,
        panelHost: CmsUrls.IsPanelContext(NavigationManager.Uri));

    private string StageClass =>
        $"cms-preview-stage cms-preview-stage--{Device.ToString().ToLowerInvariant()}{(Compact ? " cms-preview-stage--compact" : string.Empty)} {Class}";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!Editable || PageId == Guid.Empty || _attachedUrl == PreviewUrl)
        {
            return;
        }

        _module ??= await JS.InvokeAsync<IJSObjectReference>("import", ModulePath);
        _selfReference ??= DotNetObjectReference.Create(this);
        await _module.InvokeVoidAsync("attach", _frame, _selfReference, BuildFrameLabels());
        _attachedUrl = PreviewUrl;
    }

    public async Task ReloadAsync()
    {
        _module ??= await ImportAsync();
        if (_module != null)
        {
            await _module.InvokeVoidAsync("reload", _frame);
        }
    }

    /// <summary>Shows <paramref name="review"/> in the frame. Null restores the preview as it loaded.</summary>
    public Task ApplyReviewAsync(CmsPreviewOverride? review)
    {
        _review = review ?? new CmsPreviewOverride();
        _reviewActive = true;
        return PostReviewAsync();
    }

    public Task ReplayReviewAsync() => _reviewActive ? PostReviewAsync() : Task.CompletedTask;

    private async Task OnFrameLoadAsync() => await ReplayReviewAsync();

    private async Task PostReviewAsync()
    {
        if (!_reviewActive || PageId == Guid.Empty)
        {
            return;
        }

        try
        {
            _module ??= await ImportAsync();
            if (_module != null)
            {
                await _module.InvokeVoidAsync("applyReview", _frame, _review ?? new CmsPreviewOverride());
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private async Task<IJSObjectReference?> ImportAsync()
    {
        try
        {
            return await JS.InvokeAsync<IJSObjectReference>("import", ModulePath);
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public async Task CopyTextAsync(string text)
    {
        _module ??= await JS.InvokeAsync<IJSObjectReference>("import", ModulePath);
        await _module.InvokeVoidAsync("copyText", text);
    }

    [JSInvokable]
    public async Task OnEditorMessageAsync(string json)
    {
        CmsEditorMessage? message;
        try
        {
            message = JsonSerializer.Deserialize<CmsEditorMessage>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (message == null || string.IsNullOrEmpty(message.Type))
        {
            return;
        }

        message.Html = Limit(message.Html);
        message.OuterHtml = Limit(message.OuterHtml);
        await OnMessage.InvokeAsync(message);
    }

    private Dictionary<string, string> BuildFrameLabels() => new()
    {
        ["moveUp"] = L["CmsEditor:MoveUp"],
        ["moveDown"] = L["CmsEditor:MoveDown"],
        ["duplicate"] = L["CmsEditor:Duplicate"],
        ["saveAsTemplate"] = L["CmsEditor:SaveAsTemplate"],
        ["askAi"] = L["CmsEditor:AskAi"],
        ["remove"] = L["CmsEditor:DeleteSection"],
        ["addSection"] = L["CmsEditor:AddSection"],
        ["linkPrompt"] = L["CmsEditor:LinkPrompt"]
    };

    private static string? Limit(string? value) =>
        value == null || value.Length <= MaxMessageTextLength ? value : value[..MaxMessageTextLength];

    public async ValueTask DisposeAsync()
    {
        if (_module != null)
        {
            try
            {
                await _module.InvokeVoidAsync("detach", _frame);
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }

        _selfReference?.Dispose();
    }
}
