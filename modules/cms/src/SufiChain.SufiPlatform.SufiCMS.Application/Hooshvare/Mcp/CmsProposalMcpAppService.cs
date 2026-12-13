using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Html;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.SufiCMS.Site;
using Volo.Abp;
using static SufiChain.SufiPlatform.SufiCMS.PendingActions.CmsPendingActionPayloads;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare.Mcp;

/// <summary>
/// Proposal tools. Each one only records a <see cref="CmsPendingAction"/> and returns its id; the chat shows a
/// confirmation card and nothing runs until the user confirms it there.
/// </summary>
[Authorize(CMSPermissions.Pages.Default)]
public class CmsProposalMcpAppService : SufiApplicationService
{
    private const int MaxImportPages = 20;
    private const int MaxImportImages = 100;
    private const int MaxFetchedContentLength = 40_000;

    protected CmsPendingActionManager PendingActionManager => LazyServiceProvider.LazyGetRequiredService<CmsPendingActionManager>();
    protected CmsSiteSettingsProvider SiteSettingsProvider => LazyServiceProvider.LazyGetRequiredService<CmsSiteSettingsProvider>();
    protected IPageAppService PageAppService => LazyServiceProvider.LazyGetRequiredService<IPageAppService>();
    protected IHooshvareCatalogAppService HooshvareCatalog => LazyServiceProvider.LazyGetRequiredService<IHooshvareCatalogAppService>();
    protected IAIService AIService => LazyServiceProvider.LazyGetRequiredService<IAIService>();

    public CmsProposalMcpAppService()
    {
        LocalizationResource = typeof(SufiCMSResource);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.MediaRequestUpload,
        "Asks the user to upload an image or file into the site media library. Use when cms.media.search finds nothing suitable. " +
        "The chat shows an upload card; after the user uploads and confirms, the file is placed into targetElementId (a data-cms-id) when given. " +
        "Do not describe the file as uploaded until the result arrives in the next turn.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Media.Upload)]
    public virtual Task<object> MediaRequestUploadAsync(string purpose, string? targetElementId = null, string? folderPath = null)
    {
        return ProposeAsync(
            CmsPendingActionKind.Upload,
            purpose,
            new Upload
            {
                Purpose = purpose,
                TargetElementId = targetElementId,
                FolderPath = CleanFolder(folderPath, CMSConsts.MediaUploadsFolder)
            });
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.MediaProposeGenerate,
        "Proposes generating an image with AI. Use only when the user explicitly asks for a generated image. " +
        "The user can edit the prompt, size and alt text before confirming; generation uses the monthly image quota. " +
        "size is 1024x1024, 1536x1024 or 1024x1536.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Media.Generate)]
    public virtual async Task<object> MediaProposeGenerateAsync(string prompt, string alt, string? size = null, string? targetElementId = null)
    {
        var scope = CmsHooshvareTurnScope.Current;
        var workspaceName = string.Empty;
        if (!string.IsNullOrWhiteSpace(scope?.HooshvareKey))
        {
            workspaceName = (await HooshvareCatalog.GetByKeyAsync(scope!.HooshvareKey)).WorkspaceName;
        }

        return await ProposeAsync(
            CmsPendingActionKind.GenerateImage,
            alt,
            new GenerateImage
            {
                Prompt = prompt,
                Alt = alt,
                Size = size is "1536x1024" or "1024x1536" ? size : "1024x1024",
                FolderPath = CMSConsts.MediaGeneratedFolder,
                TargetElementId = targetElementId,
                WorkspaceName = workspaceName
            });
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.MediaPromoteAttachment,
        "Proposes saving an image the user attached to this chat into the site media library, optionally placing it into targetElementId. " +
        "attachmentFileId is the id of the chat attachment.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Media.Upload)]
    public virtual Task<object> MediaPromoteAttachmentAsync(Guid attachmentFileId, string alt, string? targetElementId = null)
    {
        return ProposeAsync(
            CmsPendingActionKind.PromoteAttachment,
            alt,
            new PromoteAttachment
            {
                AttachmentFileId = attachmentFileId,
                Alt = alt,
                TargetElementId = targetElementId,
                FolderPath = CMSConsts.MediaUploadsFolder
            });
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.ProposeStyleChange,
        "Call this in the same turn the user asks for a style change. Writing the proposal in the reply does not create a card. " +
        "A request to modernize or refresh how the page looks is not a palette reassignment: cssToAdd must change rhythm, width, alignment, type scale, and emphasis using existing tokens, and the same turn must patch section HTML when the structure is plain. Do not return only a recolor of the existing selectors. " +
        "On an open page the default scope is \"page\": cssToAdd is appended to that page's stylesheet and shared with every language of the page. " +
        "Do not repeat the call per culture and do not translate CSS. The page stylesheet is copied as authored, including @font-face, font-family, font, direction, unicode-bidi, writing-mode, " +
        "and physical left/right. There is no RTL or LTR rewrite. Use :dir() or [lang] for a direction exception. " +
        "The site stylesheet stays unchanged. Do not send designTokens for a page. A palette or theme (dark, light, red, or another color) " +
        "must reassign the existing color tokens --cms-color-background, --cms-color-surface, --cms-color-text, --cms-color-muted, " +
        "--cms-color-primary, --cms-color-on-primary, and --cms-color-border. Dark means dark background and surface with light text; " +
        "the named accent is --cms-color-primary. When hooshvareContext.selectedSectionId is set, that attached section is the only target: " +
        "set --cms-color-background and --cms-color-surface on [data-cms-section=\"the exact selectedSectionId\"]. " +
        "Copy the id exactly and never shorten it. --cms-color-muted is muted text, not the section background. " +
        "Do not target .cms-site while a section is attached. Otherwise put the overrides on .cms-site for the page or every section. " +
        "Do not invent properties such as --cms-button-bg, " +
        "and do not substitute a border or a single widget color for the theme. Pass scope \"site\" only when the user asks to change " +
        "the design system for the whole site; then cssToAdd is appended to the site stylesheet and designTokens is the complete new tokens JSON. " +
        "Never use scope \"site\" for the style of the page the user has open. Use logical properties.", Effect = AgentActionEffect.Write)]
    public virtual async Task<object> ProposeStyleChangeAsync(string reason, string? cssToAdd = null, string? designTokens = null, string? scope = null)
    {
        var turn = CmsHooshvareTurnScope.Current;
        if (!string.IsNullOrWhiteSpace(turn?.SelectedSectionId))
        {
            scope = CmsStyleChangeTarget.Page;
            if (!string.IsNullOrWhiteSpace(cssToAdd))
            {
                cssToAdd = CmsSectionStyleScope.ScopeToSection(cssToAdd, turn.SelectedSectionId);
            }
        }

        if (CmsStyleChangeTarget.AppliesToPage(scope, turn?.PageId))
        {
            await CheckPolicyAsync(CMSPermissions.Pages.Edit);
            if (turn?.PageId == null)
            {
                throw new BusinessException(CMSErrorCodes.PageStyleRequiresPage);
            }

            if (string.IsNullOrWhiteSpace(cssToAdd))
            {
                throw new BusinessException(CMSErrorCodes.PageStyleCssRequired);
            }

            var pageCss = await BuildPageCssAsync(turn.PageId.Value, turn.Culture, cssToAdd);
            return await ProposeAsync(
                CmsPendingActionKind.StyleChange,
                reason,
                new StyleChange
                {
                    Css = pageCss.Css,
                    Reason = reason,
                    AppliesToPage = true
                },
                culture: pageCss.Culture);
        }

        await CheckPolicyAsync(CMSPermissions.SiteSettings.EditDesignSystem);
        var settings = await SiteSettingsProvider.GetOrCreateAsync();
        if (designTokens != null)
        {
            CmsStyleGuard.ReadTokenNames(designTokens);
        }

        string? css = null;
        if (!string.IsNullOrWhiteSpace(cssToAdd))
        {
            css = string.IsNullOrWhiteSpace(settings.DraftCss)
                ? cssToAdd!.Trim()
                : settings.DraftCss!.TrimEnd() + "\n\n" + cssToAdd!.Trim();
        }

        return await ProposeAsync(
            CmsPendingActionKind.StyleChange,
            reason,
            new StyleChange { Css = css, DesignTokens = designTokens, Reason = reason },
            pageScoped: false);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.ProposeCssCleanup,
        "Proposes a cleaned-up site stylesheet: the complete stylesheet with unused or duplicate rules removed and physical properties " +
        "converted to logical ones. Keep every rule still used by pages. The user reviews a diff and confirms.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.SiteSettings.EditDesignSystem)]
    public virtual Task<object> ProposeCssCleanupAsync(string css, string reason)
    {
        return ProposeAsync(
            CmsPendingActionKind.StyleChange,
            reason,
            new StyleChange { Css = css, Reason = reason },
            pageScoped: false);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.SaveSiteDraft,
        "Proposes a first site draft during onboarding: design tokens JSON, design notes, a base stylesheet and starter pages " +
        "(kind: 0 = Page, 1 = Post, 2 = Template, 3 = Partial). Use when the site has no design system yet or the user asks for a new one. " +
        "The user reviews and confirms; pages are created as drafts.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Pages.Create)]
    public virtual Task<object> SaveSiteDraftAsync(
        string summary,
        List<SiteDraftPage> pages,
        string? designTokens = null,
        string? designNotes = null,
        string? css = null)
    {
        if (designTokens != null)
        {
            CmsStyleGuard.ReadTokenNames(designTokens);
        }

        return ProposeAsync(
            CmsPendingActionKind.SiteDraft,
            summary,
            new SiteDraft
            {
                DesignTokens = designTokens,
                DesignNotes = designNotes,
                Css = css,
                Pages = CleanPages(pages)
            },
            pageScoped: false);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.PublishPage,
        "Asks a reviewer to publish the open page. This does not publish. The page stays unpublished until a person with publish permission confirms the card on the review bar. " +
        "Never tell the user the page is live until that confirmation.", Effect = AgentActionEffect.Write)]
    public virtual Task<object> PublishPageAsync(string? culture = null)
    {
        var turn = CmsHooshvareTurnScope.Current;
        if (turn?.PageId is not Guid pageId || pageId == Guid.Empty)
        {
            throw new BusinessException(CMSErrorCodes.PageNotFound);
        }

        var resolvedCulture = string.IsNullOrWhiteSpace(turn.Culture) ? culture : turn.Culture;
        return ProposeAsync(
            CmsPendingActionKind.PublishPage,
            L["PendingAction:Kind:PublishPage"].Value,
            new PublishPage { PageId = pageId, Culture = resolvedCulture },
            culture: resolvedCulture);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.RedirectPropose,
        "Proposes a redirect from an old path to a new path, for example after a slug change or for a broken link. " +
        "type is 301 (permanent, default), 302 or 307. The user confirms.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Seo.ManageRedirects)]
    public virtual Task<object> RedirectProposeAsync(string fromPath, string toPath, string reason, RedirectType type = RedirectType.Permanent)
    {
        return ProposeAsync(
            CmsPendingActionKind.Redirect,
            reason,
            new Redirect { FromPath = NormalizePath(fromPath), ToPath = toPath.Trim(), Type = type },
            pageScoped: false);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.ImportFromUrl,
        "Imports an existing website the user owns. Call first with only url to read the page (title and text). Then call again with " +
        "the same url and pages (clean semantic HTML rebuilt with the site tokens and classes) plus imageUrls (absolute image URLs to copy into the media library). " +
        "The second call creates an import proposal the user confirms.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<object> ImportFromUrlAsync(string url, List<SiteDraftPage>? pages = null, List<string>? imageUrls = null)
    {
        var source = ParseHttpUrl(url);
        if (pages == null || pages.Count == 0)
        {
            var scope = CmsHooshvareTurnScope.Current;
            var workspaceName = string.IsNullOrWhiteSpace(scope?.HooshvareKey)
                ? string.Empty
                : (await HooshvareCatalog.GetByKeyAsync(scope!.HooshvareKey)).WorkspaceName;
            var fetched = await AIService.FetchWebAsync(new WebFetchRequest
            {
                WorkspaceName = workspaceName,
                Url = source.ToString()
            });

            var content = fetched.Content ?? string.Empty;
            return new
            {
                Url = fetched.CanonicalUrl ?? fetched.Url,
                fetched.Title,
                fetched.StatusCode,
                Truncated = fetched.Truncated || content.Length > MaxFetchedContentLength,
                Content = content.Length > MaxFetchedContentLength ? content[..MaxFetchedContentLength] : content
            };
        }

        return await ProposeAsync(
            CmsPendingActionKind.ImportSite,
            source.Host,
            new ImportSite
            {
                SourceUrl = source.ToString(),
                Pages = CleanPages(pages).Take(MaxImportPages).ToList(),
                ImageUrls = (imageUrls ?? new List<string>())
                    .Select(u => Uri.TryCreate(u, UriKind.Absolute, out var parsed) ? parsed : null)
                    .Where(u => u != null && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp))
                    .Select(u => u!.ToString())
                    .Distinct(StringComparer.Ordinal)
                    .Take(MaxImportImages)
                    .ToList()
            },
            pageScoped: false);
    }

    protected virtual async Task<(string Css, string Culture)> BuildPageCssAsync(Guid pageId, string? culture, string cssToAdd)
    {
        var page = await PageAppService.GetAsync(pageId);
        var resolved = string.IsNullOrWhiteSpace(culture) ? page.DefaultCulture : culture;
        var variant = page.Variants.FirstOrDefault(v => string.Equals(v.Culture, resolved, StringComparison.OrdinalIgnoreCase))
                      ?? throw new BusinessException(CMSErrorCodes.PageVariantNotFound).WithData("culture", resolved);
        var addition = cssToAdd.Trim();
        var css = string.IsNullOrWhiteSpace(variant.DraftCss)
            ? addition
            : variant.DraftCss!.TrimEnd() + "\n\n" + addition;
        return (css, variant.Culture);
    }

    protected virtual async Task<object> ProposeAsync<TPayload>(
        CmsPendingActionKind kind,
        string summary,
        TPayload payload,
        bool pageScoped = true,
        string? culture = null)
    {
        var scope = CmsHooshvareTurnScope.Current;
        var text = Truncate(summary, CMSConsts.MaxDescriptionLength);
        var action = await PendingActionManager.ProposeAsync(
            kind,
            string.IsNullOrWhiteSpace(text) ? kind.ToString() : text,
            payload,
            scope?.ConversationId,
            pageScoped ? scope?.PageId : null,
            pageScoped ? culture ?? scope?.Culture : null);

        return new
        {
            ActionId = action.Id,
            Kind = kind.ToString(),
            action.Summary,
            action.ExpiresAt,
            Status = CmsHooshvareReplyText.PendingConfirmationStatus,
            Notice = L["CmsHooshvare:WaitingForUserConfirmation"].Value
        };
    }

    protected static List<SiteDraftPage> CleanPages(List<SiteDraftPage>? pages)
    {
        return (pages ?? new List<SiteDraftPage>())
            .Where(p => !string.IsNullOrWhiteSpace(p.Slug) || !string.IsNullOrWhiteSpace(p.Title))
            .Select(p => new SiteDraftPage
            {
                Kind = p.Kind,
                Slug = string.IsNullOrWhiteSpace(p.Slug) ? p.Title : p.Slug,
                Title = string.IsNullOrWhiteSpace(p.Title) ? p.Slug : p.Title,
                Html = p.Html ?? string.Empty,
                Css = p.Css
            })
            .ToList();
    }

    protected static string CleanFolder(string? folderPath, string fallback)
    {
        var root = "/" + CMSConsts.MediaStructureKey + "/";
        var path = "/" + (folderPath ?? string.Empty).Trim().Trim('/');
        if (path.Contains("..", StringComparison.Ordinal) || !path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            return fallback;
        }

        return path;
    }

    protected static string NormalizePath(string path)
    {
        var trimmed = path.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute) && absolute.Scheme.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = absolute.PathAndQuery;
        }

        return trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
    }

    protected static Uri ParseHttpUrl(string url)
    {
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp))
        {
            throw new BusinessException(CMSErrorCodes.ImportUrlInvalid);
        }

        return parsed;
    }

    protected static string Truncate(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length <= max ? text : text[..max];
    }
}
