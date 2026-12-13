using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Overlays;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.Pages.Projects;

public partial class ProjectSettings
{
    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;

    private IKBArticleAppService ArticleAppService => LazyGetRequiredService(ref _articleAppService);
    private IKBArticleAppService? _articleAppService;

    protected bool CanEditProject { get; private set; }

    protected bool CanManageLanguages { get; private set; }

    protected bool CanManageAiWorkspaces { get; private set; }
    protected KnowledgeBasePublicVisibilitySummaryDto PublicVisibility { get; private set; } = new();
    protected string? PublicSwitchError { get; private set; }
    protected int PublicSwitchGeneration { get; private set; }
    protected string PublicConfirmTitle { get; private set; } = string.Empty;
    protected string PublicConfirmMessage { get; private set; } = string.Empty;
    protected string PublicConfirmAction { get; private set; } = string.Empty;
    protected SbConfirmDialogVariant PublicConfirmVariant { get; private set; } = SbConfirmDialogVariant.Default;
    private bool _publicConfirmPending;
    private bool _publicConfirmRequestedValue;
    private SbConfirmDialog? _publicConfirm;

    protected bool IsKnowledgeBaseLive =>
        _project is { IsActive: true, IsKnowledgeBasePublic: true } && !string.IsNullOrWhiteSpace(_project.Slug);

    protected bool HasPublicSlug => _project != null && !string.IsNullOrWhiteSpace(_project.Slug);

    protected string PublicStateIcon =>
        _project?.IsKnowledgeBasePublic == true ? "globe" : "lock";

    protected SbColor PublicStateColor =>
        _project == null || !_project.IsKnowledgeBasePublic
            ? SbColor.Muted
            : _project.IsActive ? SbColor.Success : SbColor.Warning;

    protected string PublicStateText =>
        _project?.IsKnowledgeBasePublic != true
            ? L["HelpDesk:KnowledgeBaseNotPublic"]
            : _project.IsActive
                ? L["HelpDesk:KnowledgeBasePublicBadge"]
                : L["HelpDesk:KnowledgeBasePublicInactive"];

    protected string PublicStateTooltip =>
        _project?.IsKnowledgeBasePublic != true
            ? L["HelpDesk:KnowledgeBaseNotPublicTooltip"]
            : _project.IsActive
                ? L["HelpDesk:KnowledgeBasePublicLiveTooltip"]
                : L["HelpDesk:KnowledgeBasePublicInactiveTooltip"];

    protected string? DefaultPublicPath =>
        _project == null || string.IsNullOrWhiteSpace(_project.Slug)
            ? null
            : $"/kb/{_project.Slug}/{_project.DefaultLanguage}";

    protected string? DefaultPublicUrl =>
        DefaultPublicPath == null ? null : NavigationManager.ToAbsoluteUri(DefaultPublicPath).ToString();

    protected string PublicSummaryText =>
        L["HelpDesk:PublicArticleSummary", FormatCount(PublicVisibility.PublicPublishedCount), FormatCount(PublicVisibility.TotalArticleCount)];

    protected async Task LoadPublicAccessAsync()
    {
        CanEditProject = await IsGrantedAsync(HelpDeskPermissions.Projects.Edit);
        PublicSwitchError = null;
        try
        {
            PublicVisibility = await ArticleAppService.GetPublicVisibilitySummaryAsync(ProjectId);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Could not load public knowledge-base counts for project {ProjectId}.", ProjectId);
            PublicVisibility = new KnowledgeBasePublicVisibilitySummaryDto();
        }
    }

    protected string FormatCount(int value) =>
        HelpDeskDisplayNumbers.FormatCount(value, CultureInfo.CurrentUICulture);

    protected string OpenLanguageLabel(string displayName) =>
        L["HelpDesk:OpenOnSiteForLanguage", displayName];

    protected string CopyLanguageLabel(string displayName) =>
        L["HelpDesk:CopyAddressForLanguage", displayName];

    protected string AiAssignmentCountText =>
        _project == null
            ? string.Empty
            : HelpDeskDisplayNumbers.FormatTemplate(
                L["KnowledgeBase:GeneralAiAssignmentCount"].Value,
                _project.AiWorkspaceAssignments.Count,
                HelpDeskAiWorkspacePurposeHooshvareDefaults.AllPurposes.Count,
                CultureInfo.CurrentUICulture);

    protected string RagConsumersTitle =>
        $"{L["KnowledgeBase:RagConsumers"]} ({FormatCount(_ragConsumers.Count)})";

    protected string LanguageUrl(string languageCode) => $"/kb/{_project?.Slug}/{languageCode}";

    protected string AbsoluteLanguageUrl(string languageCode) =>
        NavigationManager.ToAbsoluteUri(LanguageUrl(languageCode)).ToString();

    protected Task OnPublicSwitchChanged(bool isPublic)
    {
        if (_project == null || _publicConfirm == null || isPublic == _project.IsKnowledgeBasePublic || _publicConfirmPending)
        {
            return Task.CompletedTask;
        }

        PublicSwitchError = null;
        var publishedLanguages = PublicVisibility.Languages
            .Where(language => language.PublicPublishedCount > 0)
            .Select(language => language.DisplayName)
            .ToList();
        var languageList = string.Join(
            string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "fa", StringComparison.OrdinalIgnoreCase) ? "، " : ", ",
            publishedLanguages);

        if (isPublic)
        {
            var body = L["HelpDesk:ConfirmMakePublicBody", FormatCount(PublicVisibility.PublicPublishedCount), languageList].ToString();
            if (PublicVisibility.PublicPublishedCount == 0)
            {
                body = body + " " + L["HelpDesk:WarningPublicEmpty"];
            }

            PublicConfirmTitle = L["HelpDesk:ConfirmMakePublicTitle"];
            PublicConfirmMessage = body;
            PublicConfirmAction = L["HelpDesk:ConfirmMakePublicAction"];
            PublicConfirmVariant = SbConfirmDialogVariant.Default;
        }
        else
        {
            PublicConfirmTitle = L["HelpDesk:ConfirmMakePrivateTitle"];
            PublicConfirmMessage = L["HelpDesk:ConfirmMakePrivateBody"];
            PublicConfirmAction = L["HelpDesk:ConfirmMakePrivateAction"];
            PublicConfirmVariant = SbConfirmDialogVariant.Info;
        }

        _publicConfirmRequestedValue = isPublic;
        _publicConfirmPending = true;
        return Task.CompletedTask;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!_publicConfirmPending || _publicConfirm == null || _project == null)
        {
            return;
        }

        _publicConfirmPending = false;
        var isPublic = _publicConfirmRequestedValue;
        if (!await _publicConfirm.ShowAsync())
        {
            PublicSwitchGeneration++;
            await InvokeAsync(StateHasChanged);
            return;
        }

        try
        {
            _project = MapProject(_project, await ProjectAppService.SetKnowledgeBasePublicAsync(ProjectId, new SetHelpDeskKnowledgeBasePublicInput
            {
                IsKnowledgeBasePublic = isPublic
            }));
            await Notify.SuccessAsync(isPublic ? L["HelpDesk:KnowledgeBaseNowPublic"] : L["HelpDesk:KnowledgeBaseNowPrivate"]);
            await LoadPublicAccessAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Could not change public knowledge-base access for project {ProjectId}.", ProjectId);
            PublicSwitchError = L["HelpDesk:KnowledgeBasePublicSaveFailed"];
            PublicSwitchGeneration++;
        }

        await InvokeAsync(StateHasChanged);
    }

    protected async Task CopyAddressAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", url);
        await Notify.SuccessAsync(L["HelpDesk:AddressCopied"]);
    }

    protected void SelectGeneralTab() => SelectGeneralSection();

    protected void OpenArticleEditor()
    {
        NavigationManager.NavigateTo(
            _project is { IsActive: true }
                ? KnowledgeBasePublicRoutes.CreateArticle(ProjectId)
                : KnowledgeBasePublicRoutes.CreateArticle());
    }

    private static KBProjectDto MapProject(KBProjectDto current, HelpDeskProjectDto saved)
    {
        current.Name = saved.Name;
        current.Slug = saved.Slug;
        current.Description = saved.Description;
        current.IsActive = saved.IsActive;
        current.IsKnowledgeBasePublic = saved.IsKnowledgeBasePublic;
        current.DefaultLanguage = saved.DefaultLanguage;
        current.StorageType = saved.StorageType;
        return current;
    }
}
