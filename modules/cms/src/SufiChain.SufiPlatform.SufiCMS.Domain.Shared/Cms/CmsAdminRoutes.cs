using System;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Admin editor URLs. Razor <c>@page</c> templates must stay identical to the template constants.
/// </summary>
public static class CmsAdminRoutes
{
    public const string AdminRoot = "/panel/admin/cms";
    public const string WorkplaceRoot = "/panel/cms";
    public const string ContentEditorRoute = AdminRoot + "/content";
    public const string WorkplaceContentEditorRoute = WorkplaceRoot + "/content";
    public const string PagesEditorRoute = WorkplaceRoot + "/pages";
    public const string SectionTemplatesRoute = AdminRoot + "/section-templates";

    public const string ContentEditorTemplate = ContentEditorRoute + "/{Id:guid}";
    public const string WorkplaceContentEditorTemplate = WorkplaceContentEditorRoute + "/{Id:guid}";
    public const string PagesEditorTemplate = PagesEditorRoute + "/{Id:guid}";
    public const string SectionTemplateEditorTemplate = SectionTemplatesRoute + "/{Id:guid}";

    public static string PageEditor(Guid id) => ContentEditorRoute + "/" + id.ToString("D");

    public static string WorkplacePageEditor(Guid id) => WorkplaceContentEditorRoute + "/" + id.ToString("D");

    public static string SectionTemplateEditor(Guid id) => SectionTemplatesRoute + "/" + id.ToString("D");

    /// <summary>
    /// True when <paramref name="url"/> fills <paramref name="routeTemplate"/>, including a <c>{name:guid}</c> segment.
    /// A slug does not satisfy the guid constraint.
    /// </summary>
    public static bool Matches(string routeTemplate, string url)
    {
        var routeParts = Split(routeTemplate);
        var urlParts = Split(url);
        if (routeParts.Length != urlParts.Length)
        {
            return false;
        }

        for (var i = 0; i < routeParts.Length; i++)
        {
            var routePart = routeParts[i];
            if (routePart.Length >= 2 && routePart[0] == '{' && routePart[routePart.Length - 1] == '}')
            {
                var token = routePart.Substring(1, routePart.Length - 2);
                var colon = token.IndexOf(':');
                var constraint = colon >= 0 ? token.Substring(colon + 1) : string.Empty;
                if (string.Equals(constraint, "guid", StringComparison.OrdinalIgnoreCase)
                    && !Guid.TryParse(urlParts[i], out _))
                {
                    return false;
                }

                continue;
            }

            if (!string.Equals(routePart, urlParts[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static string[] Split(string path)
    {
        return (path ?? string.Empty).Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
