using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

public class CmsDraftSaveResult
{
    public PageVariant Variant { get; set; } = default!;
    public List<CmsStyleGuardIssue> StyleIssues { get; set; } = new();
    public Guid? RevisionId { get; set; }
}

public class CmsDraftPreview
{
    public string Html { get; set; } = string.Empty;
    public List<CmsStyleGuardIssue> StyleIssues { get; set; } = new();
}

/// <summary>
/// Single write path for page drafts (editor, inline edits, Hooshvare tools, restores, imports):
/// annotation, script permission, style guard, autosave revisions, edit locks and media usage.
/// </summary>
public class CmsPageDraftService : ITransientDependency
{
    public const string SiteRevisionCulture = "*";

    protected IPageRepository PageRepository { get; }
    protected IPageRevisionRepository RevisionRepository { get; }
    protected ICmsMediaUsageRepository MediaUsageRepository { get; }
    protected CmsSiteSettingsProvider SiteSettingsProvider { get; }
    protected CmsHtmlAnnotator Annotator { get; }
    protected CmsStyleGuard StyleGuard { get; }
    protected IPermissionChecker PermissionChecker { get; }
    protected ICurrentUser CurrentUser { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IClock Clock { get; }

    public CmsPageDraftService(
        IPageRepository pageRepository,
        IPageRevisionRepository revisionRepository,
        ICmsMediaUsageRepository mediaUsageRepository,
        CmsSiteSettingsProvider siteSettingsProvider,
        CmsHtmlAnnotator annotator,
        CmsStyleGuard styleGuard,
        IPermissionChecker permissionChecker,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        PageRepository = pageRepository;
        RevisionRepository = revisionRepository;
        MediaUsageRepository = mediaUsageRepository;
        SiteSettingsProvider = siteSettingsProvider;
        Annotator = annotator;
        StyleGuard = styleGuard;
        PermissionChecker = permissionChecker;
        CurrentUser = currentUser;
        CurrentTenant = currentTenant;
        GuidGenerator = guidGenerator;
        Clock = clock;
    }

    /// <summary>Runs the same checks as <see cref="SaveAsync"/> and returns the annotated HTML without writing.</summary>
    public virtual async Task<CmsDraftPreview> PreviewAsync(
        Page page,
        PageVariant variant,
        string html,
        string? css,
        string? js,
        PageRevisionSource source,
        bool userConfirmedNewStyles = false,
        string? existingHtml = null)
    {
        EnsureNotLockedByOther(page);
        await EnsureScriptPermissionAsync(variant.DraftJs, js);

        var annotated = Annotator.Annotate(html);
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        var issues = CheckStyles(settings, annotated, css, userConfirmedNewStyles);

        // Manual edits only warn; generated content must not introduce styles without a confirmed StyleChange.
        // Issues already present in the previous draft (for example user-authored inline styles) do not block.
        if (source == PageRevisionSource.Hooshvare)
        {
            var existing = CheckStyles(settings, existingHtml ?? variant.DraftHtml, variant.DraftCss, false)
                .Select(x => (x.Code, x.Detail))
                .ToHashSet();
            var introduced = issues.Where(x => x.IsBlocking && !existing.Contains((x.Code, x.Detail))).ToList();
            if (introduced.Count > 0)
            {
                throw new BusinessException(CMSErrorCodes.StyleGuardRejected)
                    .WithData("issues", string.Join("; ", introduced.Select(x => x.Code + ": " + x.Detail)));
            }
        }

        return new CmsDraftPreview { Html = annotated, StyleIssues = issues };
    }

    public virtual async Task<CmsDraftSaveResult> SaveAsync(
        Page page,
        PageVariant variant,
        string html,
        string? css,
        string? js,
        PageRevisionSource source,
        bool userConfirmedNewStyles = false)
    {
        // JS and CSS stay Unicode. A Latin-1 misread of UTF-8 is repaired before style checks, the row, and the other cultures.
        css = CmsPageCodeEncoding.Normalize(css);
        js = CmsPageCodeEncoding.Normalize(js);
        var preview = await PreviewAsync(page, variant, html, css, js, source, userConfirmedNewStyles);
        var newHtml = preview.Html;
        var newCss = NullIfBlank(css);
        var newJs = NullIfBlank(js);
        var previousCss = variant.DraftCss;
        var previousJs = variant.DraftJs;
        // The row written below is the result. Snapshot the current draft first when it is not already
        // stored, and do not merge the result into that snapshot, or compare loses the previous look.
        var preservedPrevious = !SameDraft(variant.DraftHtml, variant.DraftCss, variant.DraftJs, newHtml, newCss, newJs)
                                && await PreserveUnstoredDraftAsync(page.Id, variant.Culture, variant.DraftHtml, variant.DraftCss, variant.DraftJs, source);
        variant.SetDraft(newHtml, newCss, newJs, Clock.Now);
        var sharedCultures = await ShareAssetsAsync(page, variant, previousCss, previousJs, newCss, newJs, source);
        var revisionId = await RecordRevisionAsync(
            page.Id, variant.Culture, variant.DraftHtml, variant.DraftCss, variant.DraftJs, source, allowMerge: !preservedPrevious);
        await PageRepository.UpdateAsync(page, autoSave: true);
        await RebuildMediaUsageAsync(page, variant);
        foreach (var culture in sharedCultures)
        {
            var shared = page.FindVariant(culture);
            if (shared != null)
            {
                await RebuildMediaUsageAsync(page, shared);
            }
        }

        return new CmsDraftSaveResult { Variant = variant, StyleIssues = preview.StyleIssues, RevisionId = revisionId };
    }

    /// <summary>
    /// Copies the authored page stylesheet and script onto the other languages.
    /// The stylesheet copy keeps <c>@font-face</c>, font, direction, and physical left/right.
    /// There is no RTL or LTR rewrite.
    /// </summary>
    private async Task<List<string>> ShareAssetsAsync(
        Page page,
        PageVariant edited,
        string? previousCss,
        string? previousJs,
        string? newCss,
        string? newJs,
        PageRevisionSource source)
    {
        var cssChanged = !SameAsset(previousCss, newCss);
        var jsChanged = !SameAsset(previousJs, newJs);
        var cultures = new List<string>();
        if (!cssChanged && !jsChanged)
        {
            return cultures;
        }

        foreach (var other in page.Variants.ToList())
        {
            if (string.Equals(other.Culture, edited.Culture, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var css = other.DraftCss;
            if (cssChanged && CmsSharedPageAssets.ChangesOtherCulture(newCss, other.DraftCss))
            {
                css = CmsSharedPageAssets.Share(newCss, other.DraftCss);
            }

            var js = jsChanged ? newJs : other.DraftJs;
            if (SameDraft(other.DraftHtml, other.DraftCss, other.DraftJs, other.DraftHtml, css, js))
            {
                continue;
            }

            var preserved = await PreserveUnstoredDraftAsync(page.Id, other.Culture, other.DraftHtml, other.DraftCss, other.DraftJs, source);
            other.SetDraft(other.DraftHtml, css, js, Clock.Now);
            await RecordRevisionAsync(
                page.Id, other.Culture, other.DraftHtml, other.DraftCss, other.DraftJs, source, allowMerge: !preserved);
            cultures.Add(other.Culture);
        }

        return cultures;
    }

    /// <summary>Saves HTML that was already structurally edited (inline patches, section actions).</summary>
    public virtual Task<CmsDraftSaveResult> SaveHtmlAsync(Page page, PageVariant variant, string html, PageRevisionSource source)
    {
        return SaveAsync(page, variant, html, variant.DraftCss, variant.DraftJs, source);
    }

    public virtual async Task<Guid> RecordRevisionAsync(
        Guid? pageId, string culture, string html, string? css, string? js, PageRevisionSource source, bool allowMerge = true)
    {
        var now = Clock.Now;
        var latest = await RevisionRepository.FindLatestAsync(pageId, culture);
        if (allowMerge && latest != null && source != PageRevisionSource.Publish && latest.CanMerge(CurrentUser.Id, source, now))
        {
            latest.Update(html, css, js, now);
            await RevisionRepository.UpdateAsync(latest, autoSave: true);
            return latest.Id;
        }

        var revision = await RevisionRepository.InsertAsync(
            new PageRevision(GuidGenerator.Create(), pageId, culture, html, css, js, source, now, CurrentTenant.Id),
            autoSave: true);

        var all = await RevisionRepository.GetListByPageAsync(pageId, culture, int.MaxValue);
        var stale = all.OrderByDescending(x => x.LastSavedAt).Skip(CMSConsts.MaxRevisionsPerVariant).ToList();
        if (stale.Count > 0)
        {
            await RevisionRepository.DeleteManyAsync(stale, autoSave: true);
        }

        return revision.Id;
    }

    /// <summary>
    /// Inserts <paramref name="html"/> as its own revision when the latest row is missing or holds something else.
    /// Returns true when a new row was written.
    /// </summary>
    private async Task<bool> PreserveUnstoredDraftAsync(Guid pageId, string culture, string? html, string? css, string? js, PageRevisionSource source)
    {
        if (string.IsNullOrEmpty(html) && NullIfBlank(css) == null && NullIfBlank(js) == null)
        {
            return false;
        }

        var latest = await RevisionRepository.FindLatestAsync(pageId, culture);
        if (latest != null && SameDraft(latest.Html, latest.Css, latest.Js, html, css, js))
        {
            return false;
        }

        await RecordRevisionAsync(pageId, culture, html ?? string.Empty, css, js, source, allowMerge: false);
        return true;
    }

    private static bool SameDraft(string? html, string? css, string? js, string? otherHtml, string? otherCss, string? otherJs) =>
        string.Equals(html ?? string.Empty, otherHtml ?? string.Empty, StringComparison.Ordinal)
        && SameAsset(css, otherCss)
        && SameAsset(js, otherJs);

    private static bool SameAsset(string? value, string? other) =>
        string.Equals(NullIfBlank(value), NullIfBlank(other), StringComparison.Ordinal);

    public virtual async Task RebuildMediaUsageAsync(Page page, PageVariant variant)
    {
        var existing = await MediaUsageRepository.GetListByPageAsync(page.Id, variant.Culture);
        var wanted = CmsHtml.ExtractMediaIds(variant.DraftHtml, variant.DraftCss, variant.PublishedHtml, variant.PublishedCss)
            .Select(id => (FileId: id, Kind: CmsMediaUsageKind.Body))
            .ToList();
        if (variant.CoverImageFileId.HasValue)
        {
            wanted.Add((variant.CoverImageFileId.Value, CmsMediaUsageKind.Cover));
        }
        if (variant.OgImageFileId.HasValue)
        {
            wanted.Add((variant.OgImageFileId.Value, CmsMediaUsageKind.OgImage));
        }

        wanted = wanted.Distinct().ToList();
        var toDelete = existing.Where(x => !wanted.Contains((x.FileId, x.Kind))).ToList();
        var toInsert = wanted
            .Where(w => !existing.Any(x => x.FileId == w.FileId && x.Kind == w.Kind))
            .Select(w => new CmsMediaUsage(GuidGenerator.Create(), w.FileId, page.Id, variant.Culture, w.Kind, CurrentTenant.Id))
            .ToList();

        if (toDelete.Count > 0)
        {
            await MediaUsageRepository.DeleteManyAsync(toDelete, autoSave: true);
        }
        if (toInsert.Count > 0)
        {
            await MediaUsageRepository.InsertManyAsync(toInsert, autoSave: true);
        }
    }

    public virtual async Task EnsureScriptPermissionAsync(string? currentJs, string? newJs)
    {
        if (string.Equals(NullIfBlank(currentJs), NullIfBlank(newJs), StringComparison.Ordinal))
        {
            return;
        }

        if (!await PermissionChecker.IsGrantedAsync(CMSPermissions.Pages.EditScripts))
        {
            throw new BusinessException(CMSErrorCodes.ScriptPermissionRequired);
        }
    }

    public virtual void EnsureNotLockedByOther(Page page)
    {
        if (CurrentUser.Id.HasValue && page.IsLockedByOther(CurrentUser.Id.Value, Clock.Now))
        {
            throw new BusinessException(CMSErrorCodes.PageLockedByAnotherUser);
        }
    }

    public virtual async Task<(Page Page, PageVariant Variant)> GetVariantAsync(Guid pageId, string culture)
    {
        var page = await PageRepository.FindAsync(pageId, includeDetails: true)
                   ?? throw new BusinessException(CMSErrorCodes.PageNotFound);
        if (!CmsEditorPageLookup.CanCurrentTenantWrite(page.TenantId, CurrentTenant.Id))
        {
            throw new BusinessException(CMSErrorCodes.PageNotFound);
        }

        var variant = page.FindVariant(culture) ?? throw new BusinessException(CMSErrorCodes.PageVariantNotFound).WithData("culture", culture);
        return (page, variant);
    }

    protected virtual List<CmsStyleGuardIssue> CheckStyles(SiteSettings settings, string? html, string? css, bool userConfirmedNewStyles)
    {
        return StyleGuard.Check(new CmsStyleGuardInput
        {
            Html = html,
            PageCss = css,
            GlobalCss = settings.DraftCss,
            DesignTokensJson = settings.DesignTokens,
            AllowPageLevelStyles = settings.AllowPageLevelStyles,
            UserConfirmedNewStyles = userConfirmedNewStyles
        });
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
