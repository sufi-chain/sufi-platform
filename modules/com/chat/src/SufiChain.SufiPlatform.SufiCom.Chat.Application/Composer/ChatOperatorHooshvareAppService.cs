using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Composer;

[Authorize(ChatPermissions.Inbox.Reply)]
public class ChatOperatorHooshvareAppService : ChatAppService, IChatOperatorHooshvareAppService
{
    protected IChatSessionRepository SessionRepository { get; }

    protected IChatUsageGuard UsageGuard { get; }

    protected IHooshvareRuntimeAppService? HooshvareRuntimeAppService { get; }

    protected IPlatformHooshvareResolver? PlatformHooshvareResolver { get; }

    protected IChatAiEnablement AiEnablement { get; }

    public ChatOperatorHooshvareAppService(
        IChatSessionRepository sessionRepository,
        IChatUsageGuard usageGuard,
        IHooshvareRuntimeAppService hooshvareRuntimeAppService,
        IPlatformHooshvareResolver platformHooshvareResolver,
        IChatAiEnablement aiEnablement)
    {
        SessionRepository = sessionRepository;
        UsageGuard = usageGuard;
        HooshvareRuntimeAppService = hooshvareRuntimeAppService;
        PlatformHooshvareResolver = platformHooshvareResolver;
        AiEnablement = aiEnablement;
    }

    public ChatOperatorHooshvareAppService(
        IChatSessionRepository sessionRepository,
        IChatUsageGuard usageGuard,
        IChatAiEnablement aiEnablement,
        IServiceProvider serviceProvider)
    {
        SessionRepository = sessionRepository;
        UsageGuard = usageGuard;
        AiEnablement = aiEnablement;
        HooshvareRuntimeAppService = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        PlatformHooshvareResolver = serviceProvider.GetService<IPlatformHooshvareResolver>();
    }

    public virtual async Task<ChatOperatorHooshvareResultDto> AssistAsync(ChatOperatorHooshvareInput input)
    {
        if (HooshvareRuntimeAppService is null || PlatformHooshvareResolver is null ||
            !await AiEnablement.IsInvocationAllowedAsync())
        {
            throw new BusinessException(ChatErrorCodes.AiUnavailable);
        }

        var session = await SessionRepository.GetAsync(input.SessionId);
        await EnsureCanAccessSessionAsync(session);
        var usageResult = await UsageGuard.CheckCanInvokeAiAsync(
            input.SessionId,
            ChatAiOperationKind.SuggestReply);

        if (!usageResult.IsAllowed)
        {
            throw new BusinessException(usageResult.LocalizationKey ?? ChatErrorCodes.AiUnavailable);
        }

        var reservationId = await UsageGuard.ReserveAiUsageAsync(
            input.SessionId,
            ChatAiOperationKind.SuggestReply);

        try
        {
            var userMessage = BuildUserMessage(input);
            var connectorMetadata = session.GetConnectorMetadata();

            var hooshvareId = await PlatformHooshvareResolver.GetRuntimeIdByKeyAsync(ChatHooshvareKeys.OperatorReply.Key);

            var response = await HooshvareRuntimeAppService.SendAsync(new HooshvareRuntimeRequestDto
            {
                HooshvareId = hooshvareId,
                Message = $"Operation: {input.Operation}\n\n{userMessage}",
                SessionId = session.Id,
                PersistChatSession = false,
                MetadataJson = HooshvareRequestContextMetadata.BuildJson(
                    new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["conversation"] = JsonSerializer.Serialize(new
                        {
                            session.Id,
                            session.Title,
                            session.Status
                        }),
                        ["customer"] = JsonSerializer.Serialize(new
                        {
                            DisplayName = connectorMetadata?.ExternalParticipantName
                        }),
                        ["channel"] = session.ChannelOrigin.ToString()
                    })
            });

            await UsageGuard.RecordAiUsageAsync(reservationId, new ChatAiUsageRecord
            {
                OperatorUserId = CurrentUser.Id,
                PromptTokens = response.InputTokens ?? 0,
                CompletionTokens = response.OutputTokens ?? 0,
                TotalTokens = response.TotalTokens ?? (response.InputTokens ?? 0) + (response.OutputTokens ?? 0),
                ProviderName = response.Model,
                WorkspaceName = response.WorkspaceName
            });

            var suggested = (response.Message ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(suggested))
            {
                throw new BusinessException(ChatErrorCodes.AiUnavailable);
            }

            return new ChatOperatorHooshvareResultDto
            {
                SuggestedText = suggested,
                WorkspaceName = response.WorkspaceName,
                TotalTokens = response.TotalTokens
            };
        }
        catch
        {
            await UsageGuard.ReleaseAiReservationAsync(reservationId);
            throw;
        }
    }

    protected virtual string BuildUserMessage(ChatOperatorHooshvareInput input)
    {
        return input.Operation switch
        {
            ChatOperatorHooshvareOperation.GenerateFromPrompt =>
                string.IsNullOrWhiteSpace(input.Prompt)
                    ? throw new BusinessException(ChatErrorCodes.MessageContentRequired)
                    : input.Prompt.Trim(),
            _ => string.IsNullOrWhiteSpace(input.DraftText)
                ? throw new BusinessException(ChatErrorCodes.MessageContentRequired)
                : input.DraftText.Trim()
        };
    }
}
