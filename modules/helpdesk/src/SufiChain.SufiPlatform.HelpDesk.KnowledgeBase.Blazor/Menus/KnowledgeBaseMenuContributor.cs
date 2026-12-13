using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Localization;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Microsoft.Extensions.Localization;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Menus;

public class KnowledgeBaseMenuContributor : IMenuContributor
{
    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name != StandardMenus.Main)
        {
            return;
        }

        var l = context.GetLocalizer<KnowledgeBaseResource>();

        var helpDeskMenu = context.Menu.Items.FirstOrDefault(x => x.Name == KnowledgeBaseMenus.HelpDesk)
            ?? new ApplicationMenuItem(
                KnowledgeBaseMenus.HelpDesk,
                l["Menu:HelpDesk"],
                icon: "life-buoy",
                order: 42
            )
            {
                IsCollapsed = false
            };

        helpDeskMenu.IsCollapsed = false;

        if (!context.Menu.Items.Contains(helpDeskMenu))
        {
            context.Menu.AddItem(helpDeskMenu);
        }

        helpDeskMenu.AddItem(new ApplicationMenuItem(
            KnowledgeBaseMenus.Articles,
            l["Menu:KBArticles"],
            url: "/panel/helpdesk/kb/articles",
            icon: "file-text",
            order: 4
        ).RequirePermissions(KnowledgeBasePermissions.Articles.Default)
        .RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase));

        helpDeskMenu.AddItem(new ApplicationMenuItem(
            KnowledgeBaseMenus.ArticleCreate,
            l["Menu:CreateKBArticle"],
            url: "/panel/helpdesk/kb/articles/create",
            icon: "plus",
            order: 5
        ).RequirePermissions(KnowledgeBasePermissions.Articles.Create)
        .RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase));

        var administration = context.Menu.GetAdministration();
        var setup = administration.Items.FirstOrDefault(item => item.Name == "SufiHelpDesk.Setup")
            ?? new ApplicationMenuItem("SufiHelpDesk.Setup", l["Menu:HelpDesk"], icon: "life-buoy", order: 7)
            {
                IsCollapsed = false
            };
        if (!administration.Items.Contains(setup))
        {
            administration.AddItem(setup);
        }

        setup.AddItem(new ApplicationMenuItem(
            KnowledgeBaseMenus.IndexingStatus,
            l["Menu:KBIndexingStatus"],
            url: "/panel/admin/helpdesk/kb/indexing-status",
            icon: "activity",
            order: 3
        ).RequirePermissions(KnowledgeBasePermissions.Articles.Index)
        .RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase));

        setup.AddItem(new ApplicationMenuItem(
            KnowledgeBaseMenus.ImportReview,
            l["Menu:KBImportReview"],
            url: "/panel/admin/helpdesk/kb/import-review",
            icon: "upload",
            order: 4
        ).RequirePermissions(KnowledgeBasePermissions.Articles.ImportFiles)
        .RequireFeatures(HelpDeskFeatures.Names.KnowledgeBase));


    }
}
