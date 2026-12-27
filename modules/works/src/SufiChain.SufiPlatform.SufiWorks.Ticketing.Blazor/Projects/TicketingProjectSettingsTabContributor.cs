using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.ProjectSettings;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Projects;

public class TicketingProjectSettingsTabContributor : IProjectSettingsTabContributor
{
    public Task ContributeAsync(ProjectSettingsTabContributorContext context)
    {
        context.Tabs.Add(new ProjectSettingsTabDefinition
        {
            Id = ProjectSettingsSections.Ticketing,
            TitleLocalizationKey = "HelpDesk:Section.Ticketing",
            RailLabelLocalizationKey = "HelpDesk:Section.Ticketing",
            Icon = "life-buoy",
            AnyPermissions =
            [
                TicketingPermissions.ManageRouting,
                TicketingPermissions.ManageSla,
                TicketingPermissions.ManageNotifications,
                TicketingPermissions.ManageWorkflows
            ],
            Feature = HelpDeskFeatures.Names.Ticketing,
            ComponentType = typeof(TicketingProjectSettingsSection),
            Order = 70
        });

        return Task.CompletedTask;
    }
}
