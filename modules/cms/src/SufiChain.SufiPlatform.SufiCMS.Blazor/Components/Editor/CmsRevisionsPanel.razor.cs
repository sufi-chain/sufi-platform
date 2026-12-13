using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Pages;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Editor;

/// <summary>Revision history drawer for a page variant, or for the site stylesheet and script when <see cref="PageId"/> is null.</summary>
public partial class CmsRevisionsPanel : CMSComponentBase
{
    private const string SiteCulture = "*";

    [Inject] protected IPageRevisionAppService RevisionAppService { get; set; } = default!;

    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public Guid? PageId { get; set; }
    [Parameter] public string? Culture { get; set; }
    [Parameter] public string? CurrentHtml { get; set; }
    [Parameter] public string? CurrentCss { get; set; }
    [Parameter] public string? CurrentJs { get; set; }
    [Parameter] public bool CanRestore { get; set; }
    [Parameter] public EventCallback OnRestored { get; set; }

    private List<PageRevisionDto> _revisions = [];
    private PageRevisionDetailDto? _selected;
    private bool _compareOpen;
    private bool _restoring;
    private bool _wasOpen;
    private bool _viewPending;
    private string _compareTab = "view";
    private CmsPreviewStage? _revisionPreview;
    private CmsPreviewStage? _draftPreview;

    private bool IsSite => PageId == null;

    protected override async Task OnParametersSetAsync()
    {
        if (!Open)
        {
            _compareOpen = false;
            _selected = null;
            _viewPending = false;
        }
        else if (!_wasOpen)
        {
            await LoadAsync();
        }

        _wasOpen = Open;
    }

    private async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            _revisions = await RevisionAppService.GetListAsync(new GetPageRevisionsInput
            {
                PageId = PageId,
                Culture = IsSite ? SiteCulture : Culture ?? string.Empty
            });
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task CompareAsync(PageRevisionDto revision)
    {
        try
        {
            _selected = await RevisionAppService.GetAsync(revision.Id);
            _compareTab = IsSite ? "css" : "view";
            _viewPending = !IsSite;
            _compareOpen = true;
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    private async Task RestoreAsync()
    {
        if (_selected == null || !await Message.ConfirmAsync(L["CmsRevisions:RestoreConfirm"]))
        {
            return;
        }

        _restoring = true;
        try
        {
            await RevisionAppService.RestoreAsync(_selected.Id);
            _compareOpen = false;
            await Message.SuccessAsync(L["CmsRevisions:Restored"]);
            await OnRestored.InvokeAsync();
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _restoring = false;
        }
    }

    private void CloseCompare()
    {
        _compareOpen = false;
        _viewPending = false;
    }

    private Task OnCompareTabChangedAsync(string? tab)
    {
        _compareTab = string.IsNullOrEmpty(tab) ? "view" : tab;
        _viewPending = _compareTab == "view";
        return Task.CompletedTask;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!_viewPending || _compareTab != "view" || _revisionPreview == null || _draftPreview == null || _selected == null)
        {
            return;
        }

        _viewPending = false;
        await _revisionPreview.ApplyReviewAsync(new CmsPreviewOverride
        {
            Active = true,
            Html = _selected.Html,
            PageCss = _selected.Css ?? string.Empty
        });
        await _draftPreview.ApplyReviewAsync(new CmsPreviewOverride
        {
            Active = true,
            Html = CurrentHtml ?? string.Empty,
            PageCss = CurrentCss ?? string.Empty
        });
    }

    private static SbCodeLanguage LanguageFor(string tab) => tab switch
    {
        "css" => SbCodeLanguage.Css,
        "js" => SbCodeLanguage.JavaScript,
        _ => SbCodeLanguage.Html
    };

    private string OriginalFor(string tab) => tab switch
    {
        "css" => _selected?.Css ?? string.Empty,
        "js" => _selected?.Js ?? string.Empty,
        _ => _selected?.Html ?? string.Empty
    };

    private string CurrentFor(string tab) => tab switch
    {
        "css" => CurrentCss ?? string.Empty,
        "js" => CurrentJs ?? string.Empty,
        _ => CurrentHtml ?? string.Empty
    };
}
