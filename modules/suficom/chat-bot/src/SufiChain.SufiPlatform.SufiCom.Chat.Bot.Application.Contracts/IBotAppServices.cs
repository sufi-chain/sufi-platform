using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public interface IBotDefinitionAppService : IApplicationService
{
    Task<BotDefinitionDto> GetAsync(Guid id);

    Task<PagedResultDto<BotDefinitionDto>> GetListAsync(GetBotDefinitionsInput input);

    Task<BotDefinitionDto> CreateAsync(CreateBotDefinitionInput input);

    Task<BotDefinitionDto> UpdateAsync(Guid id, UpdateBotDefinitionInput input);

    Task DeleteAsync(Guid id);

    Task<BotDefinitionDto> EnableAsync(Guid id);

    Task<BotDefinitionDto> DisableAsync(Guid id);
}

public interface IBotIntakeFlowAppService : IApplicationService
{
    Task<BotIntakeFlowDto> GetAsync(Guid id);

    Task<ListResultDto<BotIntakeFlowDto>> GetListByBotAsync(Guid botDefinitionId);

    Task<BotIntakeFlowDto?> FindPublishedAsync(Guid botDefinitionId);

    Task<BotIntakeFlowDto> CreateAsync(CreateBotIntakeFlowInput input);

    Task<BotIntakeFlowDto> SaveStepsAsync(Guid id, SaveBotIntakeFlowStepsInput input);

    Task<BotIntakeFlowDto> PublishAsync(Guid id);

    Task<BotIntakeFlowDto> UnpublishAsync(Guid id);
}

public interface IBotChannelBindingAppService : IApplicationService
{
    Task<BotChannelBindingDto> GetAsync(Guid id);

    Task<ListResultDto<BotChannelBindingDto>> GetListByBotAsync(Guid botDefinitionId);

    Task<BotChannelBindingDto> CreateAsync(CreateBotChannelBindingInput input);

    Task<BotChannelBindingDto> UpdateAsync(Guid id, UpdateBotChannelBindingInput input);

    Task<BotChannelBindingDto> RegisterWebhookAsync(Guid id);

    Task DeleteAsync(Guid id);
}

public interface IBotDefinitionLookupAppService : IApplicationService
{
    Task<BotPublicConfigDto> FindByBindingKeyAsync(string bindingKey);
}

public interface IBotSessionAppService : IApplicationService
{
    Task<BotSessionStateDto> GetAsync(Guid id);

    Task<BotSessionStateDto?> FindByChatSessionAsync(Guid chatSessionId);

    Task<ListResultDto<BotSessionStateDto>> GetListByBotAsync(Guid botDefinitionId);

    Task<BotSessionStateDto> StartAsync(StartBotSessionInput input);

    Task<BotSessionStateDto> RecordAnswerAsync(Guid id, RecordBotStepAnswerInput input);

    Task<BotSessionStateDto> HandOffAsync(Guid id);

    Task<BotSessionStateDto> CloseAsync(Guid id);
}

/// <summary>
/// Runtime reply hook. Returns fallback text when the model, the feature, or the usage guard declines.
/// The text is posted as <c>ChatMessageSenderKind.Assistant</c>, which is the live AI sender.
/// </summary>
public interface IChatBotAiReplyService : IApplicationService
{
    Task<ChatBotAiReply?> TryReplyAsync(Guid sessionStateId, string userText, CancellationToken cancellationToken = default);
}

public class ChatBotAiReply
{
    public string? Text { get; set; }

    /// <summary>True when the text came from the model. False when it is the localized fallback.</summary>
    public bool FromModel { get; set; }
}
