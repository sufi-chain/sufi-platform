using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Components;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor.Projects;

public class LiveChatProjectSettingsTabContributor : IProjectSettingsTabContributor
{
    public Task ContributeAsync(ProjectSettingsTabContributorContext context)
    {
        context.Tabs.Add(new ProjectSettingsTabDefinition
        {
            Id = ProjectSettingsSections.LiveChatInboxes,
            TitleLocalizationKey = "HelpDesk:Tab.LiveChatInboxes",
            RailLabelLocalizationKey = "HelpDesk:Section.LiveChatInboxes",
            Icon = "chat",
            Permission = LiveChatPermissions.ManageInboxes,
            Feature = HelpDeskFeatures.Names.LiveChat,
            ComponentType = typeof(LiveChatInboxesTab),
            Order = 60
        });

        return Task.CompletedTask;
    }
}
