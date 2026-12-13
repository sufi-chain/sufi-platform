using SufiChain.SufiPlatform.SufiCMS.Blocks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

[ExposeServices(typeof(ICmsBlockProvider))]
public class CoreCmsBlockProvider : ICmsBlockProvider, ISingletonDependency
{
    public IEnumerable<CmsBlockDescriptor> GetBlocks()
    {
        yield return Block(CmsBlockNames.PageContent, "Layout", null);

        yield return Block(CmsBlockNames.BlogList, "Blog", typeof(BlogListBlock),
            Number("page-size", "10"), Param("tag", CmsBlockParameterKind.Tag), Number("heading-level", "2"), Boolean("show-cover", "true"));
        yield return Block(CmsBlockNames.BlogPost, "Blog", typeof(BlogPostBlock),
            Boolean("show-title", "true"), Boolean("show-cover", "true"));
        yield return Block(CmsBlockNames.BlogRelated, "Blog", typeof(BlogRelatedBlock),
            Number("count", "3"), Param("title", CmsBlockParameterKind.Text), Number("heading-level", "2"));
        yield return Block(CmsBlockNames.TagCloud, "Blog", typeof(TagCloudBlock),
            Select("scope", "tag", "tag", "category"), Number("limit", "30"), Boolean("show-counts", "false"));
        yield return Block(CmsBlockNames.AuthorCard, "Blog", typeof(AuthorCardBlock));

        yield return Block(CmsBlockNames.Menu, "Navigation", typeof(MenuBlock),
            Param("name", CmsBlockParameterKind.MenuId), Param("label", CmsBlockParameterKind.Text));
        yield return Block("SufiCMS.Nav", "Navigation", typeof(MenuBlock),
            Param("name", CmsBlockParameterKind.MenuId), Param("label", CmsBlockParameterKind.Text));
        yield return Block("SufiCMS.TagCloud", "Blog", typeof(TagCloudBlock),
            Select("scope", "tag", "tag", "category"), Number("limit", "30"), Boolean("show-counts", "false"));
        yield return Block(CmsBlockNames.Breadcrumb, "Navigation", typeof(BreadcrumbBlock));
        yield return Block(CmsBlockNames.LanguageSwitcher, "Navigation", typeof(LanguageSwitcherBlock));
        yield return Block(CmsBlockNames.AccountLogin, "Navigation", typeof(AccountLoginBlock));
        yield return Block(CmsBlockNames.Search, "Navigation", typeof(SearchBlock),
            Number("page-size", "10"), Param("placeholder", CmsBlockParameterKind.Text));
        yield return Block(CmsBlockNames.SiteBrand, "Navigation", typeof(SiteBrandBlock),
            Select("variant", "default", "default", "reverse"), Boolean("show-name", "false"));

        yield return Block(CmsBlockNames.Partial, "Content", typeof(PartialBlock),
            Param("id", CmsBlockParameterKind.PartialId, required: true));
        yield return Block(CmsBlockNames.CookieConsent, "Content", typeof(CookieConsentBlock),
            Param("message", CmsBlockParameterKind.Text), Param("policy-url", CmsBlockParameterKind.Text), Boolean("always", "false"));

        yield return Block(CmsBlockNames.Form, "Interactive", typeof(FormBlock), interactive: true,
            Param("form", CmsBlockParameterKind.FormId, required: true), Boolean("show-title", "true"), Boolean("show-description", "true"),
            Param("submit-label", CmsBlockParameterKind.Text), Param("success-message", CmsBlockParameterKind.Text));
        yield return Block("SufiCMS.Form", "Interactive", typeof(FormBlock), interactive: true,
            Param("form", CmsBlockParameterKind.FormId, required: true), Boolean("show-title", "true"), Boolean("show-description", "true"),
            Param("submit-label", CmsBlockParameterKind.Text), Param("success-message", CmsBlockParameterKind.Text));
        yield return Block(CmsBlockNames.Engagement, "Interactive", typeof(EngagementBlock), interactive: true);
        yield return Block(CmsBlockNames.IslandTest, "Interactive", typeof(IslandTestBlock), interactive: true);
    }

    private static CmsBlockDescriptor Block(string name, string category, Type? component, params CmsBlockParameterDescriptor[] parameters) =>
        Block(name, category, component, false, parameters);

    private static CmsBlockDescriptor Block(string name, string category, Type? component, bool interactive, params CmsBlockParameterDescriptor[] parameters) =>
        new()
        {
            Name = name,
            Category = category,
            ComponentType = component,
            IsInteractive = interactive,
            DisplayNameKey = "Block:" + name + ":Name",
            DescriptionKey = "Block:" + name + ":Description",
            Parameters = parameters.ToList()
        };

    private static CmsBlockParameterDescriptor Param(string name, CmsBlockParameterKind kind, bool required = false, string? defaultValue = null) =>
        new()
        {
            Name = name,
            Kind = kind,
            Required = required,
            DefaultValue = defaultValue,
            DisplayNameKey = "BlockParameter:" + name
        };

    private static CmsBlockParameterDescriptor Number(string name, string defaultValue) => Param(name, CmsBlockParameterKind.Number, defaultValue: defaultValue);

    private static CmsBlockParameterDescriptor Boolean(string name, string defaultValue) => Param(name, CmsBlockParameterKind.Boolean, defaultValue: defaultValue);

    private static CmsBlockParameterDescriptor Select(string name, string defaultValue, params string[] options)
    {
        var parameter = Param(name, CmsBlockParameterKind.Select, defaultValue: defaultValue);
        parameter.Options = options.ToList();
        return parameter;
    }
}
