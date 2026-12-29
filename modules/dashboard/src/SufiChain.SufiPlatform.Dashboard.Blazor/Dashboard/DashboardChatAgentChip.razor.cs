using SufiChain.SufiPlatform.SufiAI.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Volo.Abp.Features;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Dashboard.Blazor.Dashboard;

/// <summary>
/// Home chip for the Chat Agent. It opens the same inbox runtime as the picker.
/// The chip follows the inbox AI gates plus the edition feature SufiAI.Hooshvare.Agents.
/// Free editions leave that feature off, so the chip stays hidden and only the Everyday Assistant remains.
/// </summary>
public partial class DashboardChatAgentChip
{
    public const string InboxUserPermission = "Chat.Inbox.User";
    public const string AgentsPermission = "SufiAI.Hooshvare.Agents";

    private IFeatureChecker? _featureChecker;
    private ISettingProvider? _settingProvider;

    private bool Visible { get; set; }

    private string Href { get; } =
        "/panel/portal/communications/chat/inbox?agentKey=" + Uri.EscapeDataString(PlatformHooshvareKeys.ChatHomeAgent);

    private IFeatureChecker FeatureChecker => LazyGetRequiredService(ref _featureChecker);

    private ISettingProvider SettingProvider => LazyGetRequiredService(ref _settingProvider);

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        Visible = await FeatureChecker.IsEnabledAsync(ChatFeatures.Enable)
            && await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Enable)
            && await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents)
            && await FeatureChecker.IsEnabledAsync(SufiAIFeatures.Enable)
            && await FeatureChecker.IsEnabledAsync(SufiAIFeatures.Workspaces)
            && await FeatureChecker.IsEnabledAsync(SufiAIFeatures.Chat)
            && await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.Enabled)
            && await IsGrantedAsync(InboxUserPermission)
            && await IsGrantedAsync(AgentsPermission);
    }
}
