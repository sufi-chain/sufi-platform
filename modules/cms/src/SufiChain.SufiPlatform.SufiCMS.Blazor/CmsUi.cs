using System;
using System.Globalization;
using System.Linq;
using System.Text;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor;

public static class CmsUi
{
    public const string AdminRoot = CmsAdminRoutes.AdminRoot;
    public const string WorkplaceRoot = CmsAdminRoutes.WorkplaceRoot;
    public const string PagesRoute = WorkplaceRoot + "/pages";
    public const string PostsRoute = WorkplaceRoot + "/posts";
    public const string TemplatesRoute = AdminRoot + "/templates";
    public const string PartialsRoute = AdminRoot + "/partials";
    public const string SectionTemplatesRoute = CmsAdminRoutes.SectionTemplatesRoute;
    public const string ContentEditorRoute = CmsAdminRoutes.ContentEditorRoute;
    public const string SiteRoute = AdminRoot + "/site";
    public const string SeoRoute = WorkplaceRoot + "/seo";
    public const string AnalyticsRoute = WorkplaceRoot + "/analytics";
    public const string EngagementRoute = WorkplaceRoot + "/engagement";
    public const string OnboardingRoute = WorkplaceRoot + "/onboarding";

    public static string PageEditor(Guid id) => CmsAdminRoutes.PageEditor(id);

    public static string WorkplacePageEditor(Guid id) => CmsAdminRoutes.WorkplacePageEditor(id);

    public static string SectionTemplateEditor(Guid id) => CmsAdminRoutes.SectionTemplateEditor(id);

    public static string ListRoute(PageKind kind, bool isSectionTemplate = false) => kind switch
    {
        PageKind.Post => PostsRoute,
        PageKind.Template => TemplatesRoute,
        PageKind.Partial when isSectionTemplate => SectionTemplatesRoute,
        PageKind.Partial => PartialsRoute,
        _ => PagesRoute
    };

    public static SbColor StatusColor(PageStatus status) => status switch
    {
        PageStatus.Published => SbColor.Success,
        PageStatus.Scheduled => SbColor.Info,
        PageStatus.Unpublished => SbColor.Warning,
        _ => SbColor.Muted
    };

    public static SbColor ReviewColor(PageReviewStatus status) => status switch
    {
        PageReviewStatus.InReview => SbColor.Info,
        PageReviewStatus.ChangesRequested => SbColor.Warning,
        PageReviewStatus.Approved => SbColor.Success,
        _ => SbColor.Muted
    };

    public static bool IsLockedByOther(Guid? lockUserId, DateTime? expiresAt, Guid? currentUserId) =>
        lockUserId.HasValue && lockUserId != currentUserId && expiresAt.HasValue && expiresAt.Value > DateTime.UtcNow;

    /// <summary>
    /// Lower-case slug. Unicode letters stay (the server accepts them). ZWNJ, ZWJ, and tatweel are removed
    /// without becoming a dash. Arabic yeh and kaf fold to the Persian forms so fa and ar share one slug.
    /// </summary>
    public static string Slugify(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormC);
        var builder = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (c is '\u200c' or '\u200d' or '\u0640')
            {
                continue;
            }

            var mapped = MapSlugChar(c);
            builder.Append(char.IsLetterOrDigit(mapped) ? mapped : '-');
        }

        var slug = string.Join("-", builder.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length <= CMSConsts.MaxSlugLength ? slug : slug[..CMSConsts.MaxSlugLength].TrimEnd('-');
    }

    private static char MapSlugChar(char c) => c switch
    {
        'ي' or 'ى' => 'ی',
        'ك' => 'ک',
        >= '\u06f0' and <= '\u06f9' => (char)('0' + (c - '\u06f0')),
        >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
        _ => c
    };

    public static string Truncate(string? text, int length) =>
        string.IsNullOrEmpty(text) || text.Length <= length ? text ?? string.Empty : text[..length] + "…";
}
