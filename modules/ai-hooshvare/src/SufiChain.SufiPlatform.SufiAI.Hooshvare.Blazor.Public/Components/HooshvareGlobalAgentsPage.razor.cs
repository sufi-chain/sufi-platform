using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareGlobalAgentsPage
{
    private readonly List<ChatAgentProfileDto> _agents = [];
    private bool _loading = true;
    private bool _allowed;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Hooshvare:AgentList"].Value;
        try
        {
            var agentsEnabled = await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents);
            var inbox = await IsGrantedAsync(ChatPermissions.Inbox.User);
            var agents = await IsGrantedAsync(AIHooshvarePermissions.Agents);
            _allowed = GlobalAiLauncherPolicy.CanOpenChatAgent(agentsEnabled, inbox, agents);
            if (!_allowed)
            {
                return;
            }

            _agents.AddRange(await Desk.GetMineAsync());
        }
        finally
        {
            _loading = false;
        }
    }
}
