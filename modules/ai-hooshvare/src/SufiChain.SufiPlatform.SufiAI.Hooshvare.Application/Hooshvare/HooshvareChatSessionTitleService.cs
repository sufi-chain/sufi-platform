using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Sets the chat session title from the first completed user/assistant exchange.
/// Shared by playground and production runtime persistence paths.
/// </summary>
public class HooshvareChatSessionTitleService : ITransientDependency
{
    protected IAbpLazyServiceProvider LazyServiceProvider { get; }

    protected IChatIntegrationService? ChatIntegrationService =>
        LazyServiceProvider.LazyGetService<IChatIntegrationService>();

    public HooshvareChatSessionTitleService(IAbpLazyServiceProvider lazyServiceProvider)
    {
        LazyServiceProvider = lazyServiceProvider;
    }

    public virtual async Task TrySetFromFirstExchangeAsync(
        Guid sessionId,
        string userMessage,
        string assistantMessage,
        bool ownedSession,
        string? treatTitleAsProvisionalWhenEquals = null,
        bool shortTitle = false)
    {
        var chat = ChatIntegrationService;
        if (chat == null)
        {
            return;
        }

        var session = ownedSession
            ? await chat.GetOwnedSessionAsync(sessionId)
            : await chat.GetSessionAsync(sessionId);

        if (!IsProvisionalTitle(session.Title, treatTitleAsProvisionalWhenEquals))
        {
            return;
        }

        var messages = ownedSession
            ? await chat.GetOwnedMessagesAsync(new GetChatMessageListInput
            {
                SessionId = sessionId,
                MaxResultCount = 50
            })
            : await chat.GetMessagesAsync(new GetChatMessageListInput
            {
                SessionId = sessionId,
                MaxResultCount = 50
            });

        var ordered = messages.Items.OrderBy(message => message.CreationTime).ToList();
        var firstUser = ordered.FirstOrDefault(message =>
            message.SenderKind is ChatMessageSenderKind.Operator or ChatMessageSenderKind.Visitor);
        var firstAssistant = ordered.FirstOrDefault(message =>
            message.SenderKind == ChatMessageSenderKind.Assistant);

        if (firstUser == null || firstAssistant == null)
        {
            return;
        }

        var title = shortTitle
            ? HooshvareConversationTitleBuilder.BuildShort(
                firstUser.Body.IsNullOrWhiteSpace() ? userMessage : firstUser.Body)
            : HooshvareConversationTitleBuilder.Build(
                firstUser.Body.IsNullOrWhiteSpace() ? userMessage : firstUser.Body,
                firstAssistant.Body.IsNullOrWhiteSpace() ? assistantMessage : firstAssistant.Body);

        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        var input = new UpdateChatSessionTitleInput { Title = title };
        if (ownedSession)
        {
            await chat.UpdateOwnedSessionTitleAsync(sessionId, input);
        }
        else
        {
            await chat.UpdateSessionTitleAsync(sessionId, input);
        }
    }

    protected virtual bool IsProvisionalTitle(string? title, string? treatTitleAsProvisionalWhenEquals = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return true;
        }

        if (!treatTitleAsProvisionalWhenEquals.IsNullOrWhiteSpace() &&
            string.Equals(title.Trim(), treatTitleAsProvisionalWhenEquals.Trim(), StringComparison.Ordinal))
        {
            return true;
        }

        // Stored business keys, or legacy "Hooshvare:…:DisplayName - {timestamp}" titles.
        return HooshvareBusinessLocalizationService.IsBusinessLocalizationKey(title);
    }
}
