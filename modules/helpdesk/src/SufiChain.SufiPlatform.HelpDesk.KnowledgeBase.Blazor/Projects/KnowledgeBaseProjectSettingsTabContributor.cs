using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Components.ProjectSettings;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Projects;

public class KnowledgeBaseProjectSettingsTabContributor : IProjectSettingsTabContributor
{
    public Task ContributeAsync(ProjectSettingsTabContributorContext context)
    {
        context.Tabs.Add(new ProjectSettingsTabDefinition
        {
            Id = ProjectSettingsSections.Menu,
            TitleLocalizationKey = "KnowledgeBase:Menu",
            RailLabelLocalizationKey = "HelpDesk:Section.Menu",
            Icon = "layout-sidebar-left",
            Permission = KnowledgeBasePermissions.Projects.Default,
            Feature = HelpDeskFeatures.Names.KnowledgeBase,
            ComponentType = typeof(CategoryNavigationTab),
            Order = 50
        });

        return Task.CompletedTask;
    }
}
