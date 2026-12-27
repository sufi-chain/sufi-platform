using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

public class LiveChatAiPolicyGate : SufiApplicationService, ILiveChatAiPolicyGate, ITransientDependency
{
    public virtual async Task<LiveChatAiPolicyResult> EvaluateAsync(
        bool isAnonymous,
        LiveChatInboxPolicy inbox,
        CancellationToken cancellationToken = default)
    {
        // Edition feature must be on for the tenant.
        var featureEnabled = await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.LiveChatAiHandoff);
        Logger.LogDebug(
            "Evaluating LiveChat AI policy. InboxId={InboxId}, ProjectId={ProjectId}, IsAnonymous={IsAnonymous}, FeatureEnabled={FeatureEnabled}, AiEnabled={AiEnabled}, AllowAnonymous={AllowAnonymous}, AllowOperatorToAiHandoff={AllowOperatorToAiHandoff}, DefaultAiHooshvareId={DefaultAiHooshvareId}, EffectiveWorkspaceId={WorkspaceId}",
            inbox.InboxId,
            inbox.ProjectId,
            isAnonymous,
            featureEnabled,
            inbox.AiEnabled,
            inbox.AllowAnonymous,
            inbox.AllowOperatorToAiHandoff,
            inbox.DefaultAiHooshvareId,
            inbox.AiWorkspaceId);

        if (!featureEnabled)
        {
            Logger.LogInformation(
                "LiveChat AI policy denied. InboxId={InboxId}, Reason=AiHandoffFeatureOff, Feature={FeatureName}",
                inbox.InboxId,
                HelpDeskFeatures.Names.LiveChatAiHandoff);
            return LiveChatAiPolicyResult.Deny("AiHandoffFeatureOff");
        }

        // Inbox must have AI enabled.
        if (!inbox.AiEnabled)
        {
            Logger.LogInformation(
                "LiveChat AI policy denied. InboxId={InboxId}, Reason=InboxAiDisabled",
                inbox.InboxId);
            return LiveChatAiPolicyResult.Deny("InboxAiDisabled");
        }

        // Operator→AI is an operator action. An inbox that starts with the visitor
        // hooshvare must still answer when that switch is off (sufi-chain#576).
        if (!inbox.AllowOperatorToAiHandoff &&
            inbox.InitialHandoffMode != LiveChatInitialHandoffMode.StartWithAi)
        {
            Logger.LogInformation(
                "LiveChat AI policy denied. InboxId={InboxId}, Reason=OperatorToAiHandoffDisabled, InitialHandoffMode={InitialHandoffMode}",
                inbox.InboxId,
                inbox.InitialHandoffMode);
            return LiveChatAiPolicyResult.Deny("OperatorToAiHandoffDisabled");
        }

        // Anonymous sessions are the strictest tier: they additionally require the tenant
        // setting that allows AI without an operator present.
        if (isAnonymous)
        {
            if (!inbox.AllowAnonymous)
            {
                Logger.LogInformation(
                    "LiveChat AI policy denied. InboxId={InboxId}, Reason=AnonymousNotAllowed",
                    inbox.InboxId);
                return LiveChatAiPolicyResult.Deny("AnonymousNotAllowed");
            }

            var requiresOperatorForAnonymous = await SettingProvider.IsTrueAsync(ChatSettingNames.Ai.RequireOperatorForAnonymousHandoff);
            Logger.LogDebug(
                "LiveChat AI anonymous policy checked. InboxId={InboxId}, Setting={SettingName}, RequiresOperator={RequiresOperator}",
                inbox.InboxId,
                ChatSettingNames.Ai.RequireOperatorForAnonymousHandoff,
                requiresOperatorForAnonymous);

            if (requiresOperatorForAnonymous &&
                inbox.InitialHandoffMode != LiveChatInitialHandoffMode.StartWithAi)
            {
                Logger.LogInformation(
                    "LiveChat AI policy denied. InboxId={InboxId}, Reason=AnonymousAiRequiresOperator, Setting={SettingName}, InitialHandoffMode={InitialHandoffMode}",
                    inbox.InboxId,
                    ChatSettingNames.Ai.RequireOperatorForAnonymousHandoff,
                    inbox.InitialHandoffMode);
                return LiveChatAiPolicyResult.Deny("AnonymousAiRequiresOperator");
            }

            if (requiresOperatorForAnonymous)
            {
                Logger.LogDebug(
                    "LiveChat AI anonymous operator requirement bypassed because inbox starts with AI. InboxId={InboxId}, Setting={SettingName}, InitialHandoffMode={InitialHandoffMode}",
                    inbox.InboxId,
                    ChatSettingNames.Ai.RequireOperatorForAnonymousHandoff,
                    inbox.InitialHandoffMode);
            }
        }

        Logger.LogDebug(
            "LiveChat AI policy allowed. InboxId={InboxId}, ProjectId={ProjectId}",
            inbox.InboxId,
            inbox.ProjectId);
        return LiveChatAiPolicyResult.Allow();
    }

    protected new IFeatureChecker FeatureChecker => LazyServiceProvider.LazyGetRequiredService<IFeatureChecker>();
    protected new ISettingProvider SettingProvider => LazyServiceProvider.LazyGetRequiredService<ISettingProvider>();
    protected new ILogger<LiveChatAiPolicyGate> Logger => LazyServiceProvider.LazyGetRequiredService<ILogger<LiveChatAiPolicyGate>>();
}
