using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

/// <summary>
/// Reads a channel bot token. ChatBot bindings stay on <see cref="IBotTelegramCredentialReader"/>.
/// </summary>
public interface ITelegramBotConnectionCredentialSource
{
    Task<BotTelegramCredential?> FindAsync(Guid connectionId, CancellationToken cancellationToken = default);
}
