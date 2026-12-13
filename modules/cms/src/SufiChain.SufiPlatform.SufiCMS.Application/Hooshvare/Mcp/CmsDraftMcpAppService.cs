using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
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
/// Draft-only write tools. Nothing here publishes; every save records a Hooshvare revision the user can
/// roll back, and the style guard rejects saves that introduce styles outside the site design system.
/// </summary>
[Authorize(CMSPermissions.Pages.Edit)]
public class CmsDraftMcpAppService : SufiApplicationService
{
    protected IPageAppService PageAppService => LazyServiceProvider.LazyGetRequiredService<IPageAppService>();
    protected ICmsInlineEditAppService InlineEditAppService => LazyServiceProvider.LazyGetRequiredService<ICmsInlineEditAppService>();
    protected IEngagementModerationAppService ModerationAppService => LazyServiceProvider.LazyGetRequiredService<IEngagementModerationAppService>();
    protected CmsSectionEditor SectionEditor => LazyServiceProvider.LazyGetRequiredService<CmsSectionEditor>();
    protected CmsPageDraftService DraftService => LazyServiceProvider.LazyGetRequiredService<CmsPageDraftService>();
    protected CmsQuotaService QuotaService => LazyServiceProvider.LazyGetRequiredService<CmsQuotaService>();
    protected CmsPendingActionManager PendingActionManager => LazyServiceProvider.LazyGetRequiredService<CmsPendingActionManager>();

    public CmsDraftMcpAppService()
    {
        LocalizationResource = typeof(SufiCMSResource);
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.PatchPageSection,
        "Call this in the same turn the user asks to change section content. Writing the new copy in the reply does not create a card. " +
        "Read the section first with cms.get_section and keep its structure, " +
        "classes and data-cms-* attributes unless the user asked to change them. " +
        "When hooshvareContext.selectedElementId or selectedOuterHtml is set, change only that element's visible words and call this tool in the same turn. " +
        "Do not ask which text to replace or what the new wording should be. " +
        "Does not save the page: the chat shows a " +
        "before/after card and the draft changes only after the user confirms. Do not say the section was updated until the user confirms that card. " +
        "A contact or form section must include <cms-block name=\"form\" form=\"KEY\"></cms-block>, where KEY is a published form key from cms.list_blocks. " +
        "FormAttached in the result is the only proof a form block is in the draft. Do not claim a form was added when it is false. " +
        "Never copy HTML or a status name into the reply. Put /panel/cms/pages/{PageId} from this result in the reply.", Effect = AgentActionEffect.Write)]
    public virtual async Task<object> PatchPageSectionAsync(Guid pageId, string sectionId, string html, string? culture = null)
    {
        html = await BindPublishedFormsAsync(html);
        await QuotaService.EnsurePageGenerationAllowedAsync();
        var resolvedCulture = await ResolveCultureAsync(pageId, culture);
        var (page, variant) = await DraftService.GetVariantAsync(pageId, resolvedCulture);
        var turn = CmsHooshvareTurnScope.Current;
        var prior = turn?.SectionPatches.LastOrDefault(patch =>
            patch.PageId == pageId && string.Equals(patch.Culture, resolvedCulture, StringComparison.OrdinalIgnoreCase));
        var baseHtml = prior?.Html ?? variant.DraftHtml;
        if (SectionEditor.GetSection(baseHtml, sectionId) == null)
        {
            throw new BusinessException(CMSErrorCodes.SectionNotFound).WithData("SectionId", sectionId);
        }

        var replaced = SectionEditor.ReplaceSection(baseHtml, sectionId, html);
        var preview = await DraftService.PreviewAsync(
            page,
            variant,
            replaced,
            variant.DraftCss,
            variant.DraftJs,
            PageRevisionSource.Hooshvare,
            existingHtml: baseHtml);

        var payload = new SectionPatch { SectionId = sectionId, Html = preview.Html };
        var summary = string.IsNullOrWhiteSpace(sectionId) ? "Section" : sectionId;
        CmsPendingAction action;
        if (prior == null)
        {
            action = await PendingActionManager.ProposeAsync(
                CmsPendingActionKind.SectionPatch,
                summary,
                payload,
                turn?.ConversationId,
                pageId,
                resolvedCulture);
            turn?.SectionPatches.Add(new CmsSectionPatchProposal
            {
                ActionId = action.Id,
                PageId = pageId,
                Culture = resolvedCulture,
                Html = preview.Html
            });
        }
        else
        {
            action = await PendingActionManager.ReplacePayloadAsync(
                prior.ActionId,
                summary,
                System.Text.Json.JsonSerializer.Serialize(payload, CmsPendingActionManager.JsonOptions));
            prior.Html = preview.Html;
        }

        var formKey = CmsFormBlockBinder.ReadBoundKey(html);
        return new
        {
            ActionId = action.Id,
            PageId = pageId,
            Culture = resolvedCulture,
            SectionId = sectionId,
            Saved = false,
            Status = CmsHooshvareReplyText.PendingConfirmationStatus,
            Notice = L["CmsHooshvare:WaitingForUserConfirmation"].Value,
            FormAttached = CmsFormBlockBinder.ContainsBoundKey(preview.Html, formKey),
            FormKey = formKey,
            StyleWarnings = preview.StyleIssues.Select(CmsPageMapper.ToDto).ToList(),
            Outline = SectionEditor.GetOutline(preview.Html)
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.InsertSection,
        "Inserts a new section into a page draft after the given section id (omit afterSectionId to append at the end). " +
        "Reuse the classes and structure of existing sections and a registered section template when one fits. Draft only. " +
        "A contact or form section must include <cms-block name=\"form\" form=\"KEY\"></cms-block>, where KEY is a published form key from cms.list_blocks. " +
        "FormAttached in the result is the only proof a form block is in the saved draft. Do not claim a form was added when it is false. " +
        "Never copy HTML or a status name into the reply. Call this when they ask to add a section to a page that already exists, not cms.save_page_draft. Put /panel/cms/pages/{PageId} from this result in the reply.", Effect = AgentActionEffect.Write)]
    public virtual async Task<object> InsertSectionAsync(Guid pageId, string html, string? afterSectionId = null, string? culture = null)
    {
        html = await BindPublishedFormsAsync(html);
        var resolvedCulture = await ResolveCultureAsync(pageId, culture);
        var result = await InlineEditAppService.PatchSectionAsync(new PatchSectionDto
        {
            PageId = pageId,
            Culture = resolvedCulture,
            AfterSectionId = afterSectionId,
            Html = html,
            Source = PageRevisionSource.Hooshvare
        });

        var formKey = CmsFormBlockBinder.ReadBoundKey(html);
        return new
        {
            PageId = pageId,
            Culture = resolvedCulture,
            Saved = true,
            FormAttached = CmsFormBlockBinder.ContainsBoundKey(result.Html, formKey),
            FormKey = formKey,
            result.StyleWarnings,
            Outline = SectionEditor.GetOutline(result.Html)
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.SavePageDraft,
        "Fills an existing item whose draft is still empty, or creates one only when the turn has no page id. " +
        "When the turn is Writer or SiteBuilder and hooshvareContext.pageId is set, that id is the only document: pass it and do not create another item. " +
        "It never replaces existing content: use cms.patch_page_section or cms.insert_section when the draft already has content. " +
        "css, when sent, is copied to every language as authored, including @font-face, font-family, direction, and physical left/right. " +
        "kind is Page or Post. Draft only; the user publishes. Call this in the same turn they ask to create or save a page. Omit pageId to create a new page. Put /panel/cms/pages/{PageId} from this result in the reply.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Pages.Create)]
    public virtual async Task<object> SavePageDraftAsync(
        string title,
        string html,
        string? slug = null,
        string? kind = null,
        Guid? pageId = null,
        string? culture = null,
        string? excerpt = null,
        string? css = null)
    {
        await QuotaService.EnsurePageGenerationAllowedAsync();
        html = await BindPublishedFormsAsync(html);

        var turn = CmsHooshvareTurnScope.Current;
        if (turn?.PageId is Guid openPageId && IsDocumentHooshvare(turn.HooshvareKey))
        {
            pageId = openPageId;
            if (string.IsNullOrWhiteSpace(culture) && !string.IsNullOrWhiteSpace(turn.Culture))
            {
                culture = turn.Culture;
            }
        }

        if (!pageId.HasValue)
        {
            var created = await PageAppService.CreateWithDraftAsync(new CreatePageDto
            {
                Kind = ResolveCreateKind(turn, kind),
                Slug = string.IsNullOrWhiteSpace(slug) ? title : slug!,
                Culture = culture,
                Title = title,
                Html = html,
                Css = css,
                Excerpt = excerpt,
                Source = PageRevisionSource.Hooshvare,
                IsSectionTemplate = turn?.IsSectionTemplate == true
            });
            if (turn != null)
            {
                turn.CreatedPageId = created.Page.Id;
            }

            return new
            {
                PageId = created.Page.Id,
                created.Page.Slug,
                Kind = created.Page.Kind.ToString(),
                Culture = created.Draft.Variant.Culture,
                created.Draft.StyleWarnings,
                Outline = SectionEditor.GetOutline(created.Draft.Variant.DraftHtml)
            };
        }

        var page = await PageAppService.GetAsync(pageId.Value);
        var existing = FindVariant(page, culture ?? page.DefaultCulture);
        if (!string.IsNullOrWhiteSpace(CmsHtml.ToPlainText(existing.DraftHtml)))
        {
            throw new BusinessException(CMSErrorCodes.PageDraftNotEmpty);
        }

        if (turn != null)
        {
            turn.CreatedPageId = page.Id;
        }

        var resolvedCulture = string.IsNullOrWhiteSpace(culture) ? page.DefaultCulture : culture!;
        var result = await PageAppService.SaveDraftAsync(page.Id, new SavePageDraftDto
        {
            Culture = resolvedCulture,
            Title = title,
            Excerpt = excerpt,
            Html = html,
            Css = css,
            Source = PageRevisionSource.Hooshvare
        });

        return new
        {
            PageId = page.Id,
            page.Slug,
            Kind = page.Kind.ToString(),
            Culture = resolvedCulture,
            result.StyleWarnings,
            Outline = SectionEditor.GetOutline(result.Variant.DraftHtml)
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.SaveTranslationDraft,
        "Saves a translated draft of a page in targetCulture. Translate the source culture's HTML text only: keep every tag, class, " +
        "id, data-cms-* attribute, block and image unchanged. Do not rewrite page CSS or JS. The stylesheet copy keeps font-family, direction, and left/right as authored. " +
        "Creates the language version when missing. Draft only.", Effect = AgentActionEffect.Write)]
    public virtual async Task<object> SaveTranslationDraftAsync(
        Guid pageId,
        string targetCulture,
        string title,
        string html,
        string? sourceCulture = null,
        string? excerpt = null)
    {
        await QuotaService.EnsurePageGenerationAllowedAsync();

        var page = await PageAppService.GetAsync(pageId);
        var source = string.IsNullOrWhiteSpace(sourceCulture) ? page.DefaultCulture : sourceCulture!;
        if (!page.Variants.Any(v => string.Equals(v.Culture, targetCulture, StringComparison.OrdinalIgnoreCase)))
        {
            page = await PageAppService.AddVariantAsync(pageId, new AddPageVariantDto
            {
                Culture = targetCulture,
                Title = title,
                CopyFromCulture = source
            });
        }

        var target = FindVariant(page, targetCulture);
        var result = await PageAppService.SaveDraftAsync(pageId, new SavePageDraftDto
        {
            Culture = target.Culture,
            Title = title,
            Excerpt = excerpt,
            CoverImageFileId = target.CoverImageFileId,
            Html = html,
            Css = target.DraftCss,
            Js = target.DraftJs,
            Source = PageRevisionSource.Hooshvare
        });

        return new
        {
            PageId = pageId,
            Culture = target.Culture,
            SourceCulture = source,
            result.Variant.IsRightToLeft,
            result.StyleWarnings,
            Outline = SectionEditor.GetOutline(result.Variant.DraftHtml)
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.SeoSaveDraftMeta,
        "Saves the SEO title and description of a page language version. Keep the title under 60 characters and the description under 160, " +
        "written in the page language and matching the page content. Omitted fields keep their current value.", Effect = AgentActionEffect.Write)]
    public virtual async Task<object> SeoSaveDraftMetaAsync(
        Guid pageId,
        string? culture = null,
        string? metaTitle = null,
        string? metaDescription = null,
        Guid? ogImageFileId = null)
    {
        var page = await PageAppService.GetAsync(pageId);
        var variant = FindVariant(page, culture ?? page.DefaultCulture);
        var saved = await PageAppService.UpdateSeoAsync(pageId, new UpdatePageSeoDto
        {
            Culture = variant.Culture,
            MetaTitle = metaTitle ?? variant.MetaTitle,
            MetaDescription = metaDescription ?? variant.MetaDescription,
            OgImageFileId = ogImageFileId ?? variant.OgImageFileId,
            CanonicalUrl = variant.CanonicalUrl,
            NoIndex = variant.NoIndex
        });

        return new
        {
            PageId = pageId,
            saved.Culture,
            saved.MetaTitle,
            saved.MetaDescription,
            saved.OgImageFileId
        };
    }

    [SufiAiMcpTool(SufiCMSHooshvareKeys.Tools.EngagementDraftReply,
        "Prepares a reply to a comment that is waiting for moderation. Nothing is posted: the reply is returned for the user to copy or edit. " +
        "Write in the comment's language and a polite, brief tone.", Effect = AgentActionEffect.Write)]
    [Authorize(CMSPermissions.Engagement.Moderate)]
    public virtual async Task<object> EngagementDraftReplyAsync(Guid commentId, string reply)
    {
        var comments = await ModerationAppService.GetPendingCommentsAsync();
        var comment = comments.FirstOrDefault(c => c.Id == commentId)
                      ?? throw new BusinessException(CMSErrorCodes.CommentNotFound);

        return new
        {
            CommentId = comment.Id,
            comment.AuthorName,
            Comment = comment.Body,
            DraftReply = reply.Trim(),
            Posted = false
        };
    }

    /// <summary>
    /// sufi-chain#340: a contact section the model wrote without a form block, or with a wrong attribute name,
    /// is rewritten to a published form key before the draft is stored. Manual editor saves do not come through here.
    /// </summary>
    protected virtual async Task<string> BindPublishedFormsAsync(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return html ?? string.Empty;
        }

        var keys = new List<CmsPublishedForm>();
        try
        {
            foreach (var source in LazyServiceProvider.LazyGetRequiredService<IEnumerable<ICmsBlockParameterValueSource>>())
            {
                if (source.Kind != CmsBlockParameterKind.FormId)
                {
                    continue;
                }

                try
                {
                    keys.AddRange((await source.GetValuesAsync()).Select(value => new CmsPublishedForm(value.Value, value.Label)));
                }
                catch (Exception exception)
                {
                    Logger.LogWarning(exception, "Published form keys could not be listed for CMS form binding.");
                }
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "CMS form binding sources could not be resolved.");
            return html;
        }

        return CmsFormBlockBinder.Bind(html, keys);
    }

    protected static PageKind ResolveCreateKind(CmsHooshvareTurnContext? turn, string? kind)
    {
        if (!string.IsNullOrWhiteSpace(turn?.PageKind)
            && Enum.TryParse<PageKind>(turn.PageKind, true, out var turnKind))
        {
            return turnKind;
        }

        return Enum.TryParse<PageKind>(kind, true, out var parsedKind) ? parsedKind : PageKind.Page;
    }

    protected static bool IsDocumentHooshvare(string? hooshvareKey) =>
        string.Equals(hooshvareKey, SufiCMSHooshvareKeys.Writer, StringComparison.Ordinal)
        || string.Equals(hooshvareKey, SufiCMSHooshvareKeys.SiteBuilder, StringComparison.Ordinal);

    protected virtual async Task<string> ResolveCultureAsync(Guid pageId, string? culture)
    {
        if (!string.IsNullOrWhiteSpace(culture))
        {
            return culture!;
        }

        var scoped = CmsHooshvareTurnScope.Current;
        if (scoped?.PageId == pageId && !string.IsNullOrWhiteSpace(scoped.Culture))
        {
            return scoped.Culture!;
        }

        return (await PageAppService.GetAsync(pageId)).DefaultCulture;
    }

    protected static PageVariantDto FindVariant(PageDto page, string? culture)
    {
        var wanted = string.IsNullOrWhiteSpace(culture) ? page.DefaultCulture : culture;
        return page.Variants.FirstOrDefault(v => string.Equals(v.Culture, wanted, StringComparison.OrdinalIgnoreCase))
               ?? throw new BusinessException(CMSErrorCodes.PageVariantNotFound).WithData("culture", wanted ?? string.Empty);
    }
}
