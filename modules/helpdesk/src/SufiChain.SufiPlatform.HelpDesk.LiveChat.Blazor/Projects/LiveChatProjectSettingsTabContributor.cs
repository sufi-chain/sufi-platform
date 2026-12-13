using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Components;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Projects;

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
