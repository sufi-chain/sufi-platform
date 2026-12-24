using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

/// <summary>
/// Chat Bot model call. Uses the same hooshvare runtime and usage guard as Chat assistant turns.
/// Transcript text only. Audio bytes are not accepted by <see cref="ChatBotAiCompletionRequest"/>.
/// </summary>
public class ChatBotAiCompletionSource : ChatAppService, IChatBotAiCompletionSource
{
    protected IChatUsageGuard UsageGuard { get; }
    protected IHooshvareRuntimeAppService? HooshvareRuntime { get; }
    protected IPlatformHooshvareResolver? HooshvareResolver { get; }
    protected IChatAssistantWorkspaceResolver WorkspaceResolver { get; }
    protected IChatSessionRepository SessionRepository { get; }
    protected IChatAiEnablement AiEnablement { get; }
    protected new ILogger<ChatBotAiCompletionSource> Logger { get; }

    public ChatBotAiCompletionSource(
        IChatUsageGuard usageGuard,
        IHooshvareRuntimeAppService hooshvareRuntime,
        IPlatformHooshvareResolver hooshvareResolver,
        IChatAssistantWorkspaceResolver workspaceResolver,
        IChatSessionRepository sessionRepository,
        IChatAiEnablement aiEnablement,
        ILogger<ChatBotAiCompletionSource> logger)
    {
        UsageGuard = usageGuard;
        HooshvareRuntime = hooshvareRuntime;
        HooshvareResolver = hooshvareResolver;
        WorkspaceResolver = workspaceResolver;
        SessionRepository = sessionRepository;
        AiEnablement = aiEnablement;
        Logger = logger;
    }

    public ChatBotAiCompletionSource(
        IChatUsageGuard usageGuard,
        IChatAssistantWorkspaceResolver workspaceResolver,
        IChatSessionRepository sessionRepository,
        IChatAiEnablement aiEnablement,
        ILogger<ChatBotAiCompletionSource> logger,
        IServiceProvider serviceProvider)
    {
        UsageGuard = usageGuard;
        WorkspaceResolver = workspaceResolver;
        SessionRepository = sessionRepository;
        AiEnablement = aiEnablement;
        Logger = logger;
        HooshvareRuntime = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        HooshvareResolver = serviceProvider.GetService<IPlatformHooshvareResolver>();
    }

    public virtual async Task<ChatBotAiCompletionResult> CompleteAsync(
        ChatBotAiCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (HooshvareRuntime is null || HooshvareResolver is null ||
            !await AiEnablement.IsInvocationAllowedAsync(cancellationToken))
        {
            return Denied();
        }

        var usage = await UsageGuard.CheckCanInvokeAiAsync(request.ChatSessionId, ChatAiOperationKind.AutoReply, cancellationToken);
        if (!usage.IsAllowed)
        {
            return Denied();
        }

        if (!string.IsNullOrWhiteSpace(request.WorkspaceName))
        {
            var resolution = await WorkspaceResolver.ResolveAsync(new ChatAssistantWorkspaceResolveContext
            {
                SessionId = request.ChatSessionId,
                ExplicitWorkspaceName = request.WorkspaceName,
                LinkedEntityType = ChatBotChannelBridge.LinkedEntityType,
                LinkedEntityId = request.BotDefinitionId.ToString("D"),
                ConversationKind = ConversationKind.Support,
                AccessMode = AccessMode.PublicAnonymous
            });
            if (string.IsNullOrWhiteSpace(resolution.WorkspaceName))
            {
                return Denied();
            }

            var session = await SessionRepository.GetAsync(request.ChatSessionId, cancellationToken: cancellationToken);
            session.SetAssistantContext(
                resolution.WorkspaceId,
                resolution.WorkspaceName,
                assistantId: null,
                externalOrchestration: session.IsExternallyOrchestrated(),
                origin: session.GetOrigin());
            await SessionRepository.UpdateAsync(session, autoSave: true, cancellationToken: cancellationToken);
        }

        var hooshvareId = await HooshvareResolver.TryGetRuntimeIdByKeyAsync(
            ChatHooshvareKeys.PublicAssistant.Key,
            cancellationToken);
        if (hooshvareId == Guid.Empty)
        {
            return Denied();
        }

        var reservationId = await UsageGuard.ReserveAiUsageAsync(
            request.ChatSessionId,
            ChatAiOperationKind.AutoReply,
            cancellationToken);
        try
        {
            var response = await HooshvareRuntime.SendAsync(new HooshvareRuntimeRequestDto
            {
                HooshvareId = hooshvareId,
                Message = request.UserText ?? string.Empty,
                SessionId = request.ChatSessionId,
                PersistChatSession = false,
                LinkedEntityType = ChatBotChannelBridge.LinkedEntityType,
                LinkedEntityId = request.BotDefinitionId.ToString("D")
            }, cancellationToken);

            await UsageGuard.RecordAiUsageAsync(reservationId, new ChatAiUsageRecord
            {
                PromptTokens = response.InputTokens ?? 0,
                CompletionTokens = response.OutputTokens ?? 0,
                TotalTokens = response.TotalTokens ?? (response.InputTokens ?? 0) + (response.OutputTokens ?? 0),
                ProviderName = response.Model,
                WorkspaceName = response.WorkspaceName
            }, cancellationToken);

            return new ChatBotAiCompletionResult
            {
                Completed = !string.IsNullOrWhiteSpace(response.Message),
                Text = response.Message
            };
        }
        catch (Exception exception)
        {
            Logger.LogWarning(
                exception,
                "Chat bot model reply failed. SessionId={SessionId}",
                request.ChatSessionId);
            try
            {
                await UsageGuard.ReleaseAiReservationAsync(reservationId, cancellationToken);
            }
            catch (Exception releaseException)
            {
                Logger.LogWarning(
                    releaseException,
                    "Chat bot could not release the AI reservation. SessionId={SessionId}",
                    request.ChatSessionId);
            }

            return Denied();
        }
    }

    protected virtual ChatBotAiCompletionResult Denied()
    {
        return new ChatBotAiCompletionResult { Denied = true };
    }
}
