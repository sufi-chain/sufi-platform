using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Forms;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Seo;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// SEO overview of pages, redirects and robots.txt. With every language showing, each page is one row and Edit
/// asks which language to open. Fields are edited in the page editor. SiteOps audits the site and proposes
/// redirects and meta drafts; proposals apply only after the user confirms them.
/// </summary>
public partial class SeoPage : CMSComponentBase
{
    public const int MetaTitleLimit = 60;
    public const int MetaDescriptionLimit = 160;

    [Inject] protected ISeoAppService SeoAppService { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    protected static readonly string[] AssistantShortcuts =
    [
        SufiCMSHooshvareKeys.Shortcuts.SiteOps.AuditSite,
        SufiCMSHooshvareKeys.Shortcuts.SiteOps.AccessibilityCheck,
        SufiCMSHooshvareKeys.Shortcuts.SiteOps.PerformanceCheck,
        SufiCMSHooshvareKeys.Shortcuts.SiteOps.SuggestRedirects
    ];

    protected List<PageSeoOverviewDto> Overview { get; set; } = [];
    protected List<RedirectRuleDto> Redirects { get; set; } = [];
    protected RobotsTxtDto? Robots { get; set; }

    protected string? ActiveTab { get; set; } = "pages";
    protected bool IssuesOnly { get; set; }
    protected string? CultureFilter { get; set; }
    protected string? Search { get; set; }

    protected CreateRedirectRuleDto NewRedirect { get; set; } = new();
    protected UpdateRedirectRuleDto EditingRedirect { get; set; } = new();
    protected string EditingRedirectFromPath { get; set; } = string.Empty;
    protected Guid EditingRedirectId { get; set; }
    protected string RobotsBody { get; set; } = string.Empty;
    protected string? RobotsStatusKey { get; set; }
    protected bool RobotsStatusIsError { get; set; }

    protected RedirectType[] RedirectTypes { get; } = Enum.GetValues<RedirectType>();
    protected bool IsSaving { get; set; }
    protected bool IsCreateRedirectDialogOpen { get; set; }
    protected bool IsEditRedirectDialogOpen { get; set; }
    protected bool IsEditLanguageDialogOpen { get; set; }
    protected SeoPageRow? EditingRow { get; set; }
    protected bool HasManageRedirectsPermission { get; set; }
    protected bool HasManageRobotsPermission { get; set; }

    private bool _assistantOpen;
    private CmsAssistantWidget? _assistant;
    private SbCodeEditor? _robotsEditor;
    private readonly CmsRobotsSaveSession _robotsSave = new();

    protected IEnumerable<string> Cultures => Overview.Select(o => o.Culture).Distinct(StringComparer.OrdinalIgnoreCase).Order();

    /// <summary>
    /// Culture/search slice shared by the issue count and the grid so the checkbox
    /// label never disagrees with the rows (and empty Clearable select values are ignored).
    /// </summary>
    protected IEnumerable<PageSeoOverviewDto> BaseFilteredOverview =>
        SeoPageFilters.BaseFilter(Overview, CultureFilter, Search);

    protected bool GroupByPage => SeoPageFilters.GroupsByPage(CultureFilter);

    protected IReadOnlyList<SeoPageRow> FilteredRows =>
        SeoPageFilters.ToRows(BaseFilteredOverview, IssuesOnly, GroupByPage, Issues);

    protected int IssueCount => SeoPageFilters.IssueCount(BaseFilteredOverview, Issues, GroupByPage);

    protected string EditLanguageTitle => EditingRow == null
        ? L["CmsSeo:EditLanguage"]
        : string.Format(L["CmsSeo:EditLanguageTitle"], EditingRow.Slug);

    private int _loadGeneration;

    protected override async Task OnInitializedAsync()
    {
        HasManageRedirectsPermission = await IsGrantedAsync(CMSPermissions.Seo.ManageRedirects);
        HasManageRobotsPermission = await IsGrantedAsync(CMSPermissions.Seo.ManageRobots);
        await LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        var generation = ++_loadGeneration;
        IsLoading = true;
        try
        {
            // Keep the previous Overview visible until the new payload arrives so a refresh
            // or overlapping load cannot flash IssueCount 152 → 0 / empty grid.
            var overviewTask = SeoAppService.GetPageSeoOverviewAsync();
            var redirectsTask = SeoAppService.GetRedirectsAsync();
            Task<RobotsTxtDto>? robotsTask = HasManageRobotsPermission
                ? SeoAppService.GetRobotsAsync()
                : null;

            var overview = await overviewTask;
            var redirects = await redirectsTask;
            if (generation != _loadGeneration)
            {
                return;
            }

            Overview = overview;
            Redirects = redirects;
            if (robotsTask != null)
            {
                var robots = await robotsTask;
                if (generation != _loadGeneration)
                {
                    return;
                }

                Robots = robots;
                RobotsBody = robots.Body;
            }
        }
        catch (Exception exception)
        {
            if (generation == _loadGeneration)
            {
                await HandleErrorAsync(exception);
            }
        }
        finally
        {
            if (generation == _loadGeneration)
            {
                IsLoading = false;
            }
        }
    }

    /// <summary>Localization keys of the SEO problems found for one page variant.</summary>
    public static List<string> Issues(PageSeoOverviewDto item)
    {
        var issues = new List<string>();
        if (item.NoIndex || item.Kind is PageKind.Partial or PageKind.Template)
        {
            return issues;
        }

        if (string.IsNullOrWhiteSpace(item.MetaTitle))
        {
            issues.Add("CmsSeo:Issue:MissingTitle");
        }
        else if (item.MetaTitle.Length > MetaTitleLimit)
        {
            issues.Add("CmsSeo:Issue:LongTitle");
        }

        if (string.IsNullOrWhiteSpace(item.MetaDescription))
        {
            issues.Add("CmsSeo:Issue:MissingDescription");
        }
        else if (item.MetaDescription.Length > MetaDescriptionLimit)
        {
            issues.Add("CmsSeo:Issue:LongDescription");
        }

        if (!item.HasOgImage)
        {
            issues.Add("CmsSeo:Issue:MissingOgImage");
        }

        return issues;
    }

    protected void OpenRow(SeoPageRow row)
    {
        if (row.IsSingleVariant)
        {
            OpenPage(row.Primary);
            return;
        }

        EditingRow = row;
        IsEditLanguageDialogOpen = true;
    }

    protected void OpenVariant(PageSeoOverviewDto item)
    {
        IsEditLanguageDialogOpen = false;
        OpenPage(item);
    }

    protected void OpenPage(PageSeoOverviewDto item) =>
        Navigation.NavigateTo($"{CmsUi.WorkplacePageEditor(item.PageId)}?culture={Uri.EscapeDataString(item.Culture)}");

    protected Task AskAboutRowAsync(SeoPageRow row)
    {
        if (row.IsSingleVariant)
        {
            return AskAboutPageAsync(row.Primary);
        }

        var cultures = string.Join(", ", row.Variants.Select(variant => variant.Culture));
        return _assistant?.AskAsync(string.Format(L["CmsSeo:AskAboutPagePrompt"], row.Titles, row.Slug, cultures))
            ?? Task.CompletedTask;
    }

    protected Task AskAboutPageAsync(PageSeoOverviewDto item) =>
        _assistant?.AskAsync(string.Format(L["CmsSeo:AskAboutPagePrompt"], item.Title, item.Slug, item.Culture)) ?? Task.CompletedTask;

    protected string VariantStatusText(PageSeoOverviewDto item)
    {
        var parts = new List<string>();
        if (!item.IsPublished)
        {
            parts.Add(L["CmsSeo:NotPublished"].Value);
        }

        if (item.NoIndex)
        {
            parts.Add(L["CmsMeta:NoIndex"].Value);
        }

        var issues = Issues(item);
        if (issues.Count == 0 && parts.Count == 0)
        {
            return L["CmsSeo:Ok"].Value;
        }

        parts.AddRange(issues.Select(issue => L[issue].Value));
        return string.Join(" · ", parts);
    }

    protected SbColor VariantBadgeColor(PageSeoOverviewDto item)
    {
        if (Issues(item).Count > 0)
        {
            return SbColor.Warning;
        }

        if (!item.IsPublished)
        {
            return SbColor.Muted;
        }

        if (item.NoIndex)
        {
            return SbColor.Info;
        }

        return SbColor.Success;
    }

    protected IDictionary<string, string> BuildAssistantContext() => new Dictionary<string, string>
    {
        [SufiCMSHooshvareKeys.Context.Operation] = ActiveTab ?? "pages"
    };

    protected async Task OnAssistantActionResolvedAsync(CmsPendingActionDto action)
    {
        await LoadAsync();
        StateHasChanged();
    }

    protected void OpenCreateRedirectDialog()
    {
        NewRedirect = new CreateRedirectRuleDto { Type = RedirectType.Permanent };
        IsCreateRedirectDialogOpen = true;
    }

    protected Task CreateRedirectAsync() => SaveAsync(async () =>
    {
        await SeoAppService.CreateRedirectAsync(NewRedirect);
        IsCreateRedirectDialogOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        Redirects = await SeoAppService.GetRedirectsAsync();
    });

    protected void OpenEditRedirectDialog(RedirectRuleDto item)
    {
        EditingRedirectId = item.Id;
        EditingRedirectFromPath = item.FromPath;
        EditingRedirect = new UpdateRedirectRuleDto
        {
            ToPath = item.ToPath,
            Type = item.Type,
            IsActive = item.IsActive,
            StartsAt = item.StartsAt,
            EndsAt = item.EndsAt
        };
        IsEditRedirectDialogOpen = true;
    }

    protected Task UpdateRedirectAsync() => SaveAsync(async () =>
    {
        await SeoAppService.UpdateRedirectAsync(EditingRedirectId, EditingRedirect);
        IsEditRedirectDialogOpen = false;
        await Message.SuccessAsync(L["SavedSuccessfully"]);
        Redirects = await SeoAppService.GetRedirectsAsync();
    });

    protected async Task DeleteRedirectAsync(RedirectRuleDto item)
    {
        if (!await Message.ConfirmAsync(string.Format(L["CmsSeo:DeleteRedirectConfirm"], item.FromPath)))
        {
            return;
        }

        await SaveAsync(async () =>
        {
            await SeoAppService.DeleteRedirectAsync(item.Id);
            await Message.SuccessAsync(L["DeletedSuccessfully"]);
            Redirects = await SeoAppService.GetRedirectsAsync();
        });
    }

    protected async Task SaveRobotsAsync()
    {
        RobotsStatusKey = null;
        IsSaving = true;
        try
        {
            var saved = await _robotsSave.SaveAsync(
                () => _robotsEditor == null ? Task.FromResult(RobotsBody) : _robotsEditor.ReadValueAsync(),
                async body =>
                {
                    Robots = await SeoAppService.UpdateRobotsAsync(new UpdateRobotsTxtDto { Body = body });
                    RobotsBody = Robots.Body;
                    return Robots.Body;
                });
            if (!saved)
            {
                RobotsStatusKey = _robotsSave.ErrorKey;
                RobotsStatusIsError = true;
                await Message.ErrorAsync(L[RobotsStatusKey!]);
                return;
            }

            if (_robotsEditor != null)
            {
                await _robotsEditor.MarkSavedAsync();
            }

            RobotsStatusKey = "CmsSeo:RobotsSaved";
            RobotsStatusIsError = false;
            await Message.SuccessAsync(L["SavedSuccessfully"]);
        }
        catch (Exception exception)
        {
            RobotsStatusKey = "CmsSeo:RobotsSaveFailed";
            RobotsStatusIsError = true;
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task SaveAsync(Func<Task> action)
    {
        IsSaving = true;
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }
}
