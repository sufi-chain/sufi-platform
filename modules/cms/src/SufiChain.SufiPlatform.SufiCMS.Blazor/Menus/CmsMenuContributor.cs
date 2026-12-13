using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.SufiCMS.Blazor;
using SufiChain.SufiPlatform.SufiCMS.Features;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;

namespace SufiChain.SufiPlatform.SufiCMS.Menus;

public class CMSMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            ConfigureMainMenu(context);
        }

        return Task.CompletedTask;
    }

    private static void ConfigureMainMenu(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<SufiCMSResource>();

        var cmsMenu = context.Menu.Items.FirstOrDefault(x => x.Name == CMSMenuNames.GroupName)
            ?? new ApplicationMenuItem(
                CMSMenuNames.GroupName,
                l["Menu:SufiCMS"],
                icon: "cms",
                order: 43);

        cmsMenu.RequireFeatures(CMSFeatures.Enable);

        if (!context.Menu.Items.Contains(cmsMenu))
        {
            context.Menu.AddItem(cmsMenu);
        }

        cmsMenu.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Pages,
            l["Menu:SufiCMS.Pages"],
            url: CmsUi.PagesRoute,
            icon: "file-text",
            order: 1
        ).RequirePermissions(CMSPermissions.Pages.Default));

        cmsMenu.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Posts,
            l["Menu:SufiCMS.Posts"],
            url: CmsUi.PostsRoute,
            icon: "newspaper",
            order: 2
        ).RequirePermissions(CMSPermissions.Pages.Default));

        var setup = GetSetup(context, l);
        setup.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Site,
            l["Menu:SufiCMS.Site"],
            url: CmsUi.SiteRoute,
            icon: "palette",
            order: 1
        ).RequirePermissions(CMSPermissions.SiteSettings.Default));

        setup.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Templates,
            l["Menu:SufiCMS.Templates"],
            url: CmsUi.TemplatesRoute,
            icon: "layout",
            order: 2
        ).RequirePermissions(CMSPermissions.Pages.Default));

        setup.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Partials,
            l["Menu:SufiCMS.Partials"],
            url: CmsUi.PartialsRoute,
            icon: "component",
            order: 3
        ).RequirePermissions(CMSPermissions.Pages.Default));

        setup.AddItem(new ApplicationMenuItem(
            CMSMenuNames.SectionTemplates,
            l["Menu:SufiCMS.SectionTemplates"],
            url: CmsUi.SectionTemplatesRoute,
            icon: "layers",
            order: 4
        ).RequirePermissions(CMSPermissions.Pages.Default));

        cmsMenu.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Seo,
            l["Menu:SufiCMS.Seo"],
            url: CmsUi.SeoRoute,
            icon: "search",
            order: 7
        ).RequirePermissions(CMSPermissions.Seo.Default)
         .RequireFeatures(CMSFeatures.Enable, CMSFeatures.EnableSeo));

        cmsMenu.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Analytics,
            l["Menu:SufiCMS.Analytics"],
            url: CmsUi.AnalyticsRoute,
            icon: "chart-line",
            order: 8
        ).RequirePermissions(CMSPermissions.Analytics.Default));

        cmsMenu.AddItem(new ApplicationMenuItem(
            CMSMenuNames.Engagement,
            l["Menu:SufiCMS.Engagement"],
            url: CmsUi.EngagementRoute,
            icon: "chat-dots",
            order: 9
        ).RequirePermissions(CMSPermissions.Engagement.Moderate)
         .RequireFeatures(CMSFeatures.Enable, CMSFeatures.EnableEngagement));
    }

    private static ApplicationMenuItem GetSetup(MenuConfigurationContext context, Microsoft.Extensions.Localization.IStringLocalizer l)
    {
        var administration = context.Menu.GetAdministration();
        var setup = administration.Items.FirstOrDefault(item => item.Name == "SufiCMS.Setup");
        if (setup != null)
        {
            return setup;
        }

        setup = new ApplicationMenuItem("SufiCMS.Setup", l["Menu:SufiCMS"], icon: "cms", order: 6)
        {
            IsCollapsed = false
        };
        administration.AddItem(setup);
        return setup;
    }
}

public static class CMSMenuNames
{
    public const string GroupName = "SufiCMS";
    public const string Pages = GroupName + ".Pages";
    public const string Posts = GroupName + ".Posts";
    public const string Templates = GroupName + ".Templates";
    public const string Partials = GroupName + ".Partials";
    public const string SectionTemplates = GroupName + ".SectionTemplates";
    public const string Site = GroupName + ".Site";
    public const string Seo = GroupName + ".Seo";
    public const string Analytics = GroupName + ".Analytics";
    public const string Engagement = GroupName + ".Engagement";
}
