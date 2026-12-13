using SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Application.Connections;

public class TelegramBotConnectionCredentialSource : ITelegramBotConnectionCredentialSource, ITransientDependency
{
    private readonly IRepository<TelegramBotConnection, Guid> _connections;
    private readonly IStringEncryptionService _encryption;
    private readonly IDataFilter _dataFilter;

    public TelegramBotConnectionCredentialSource(
        IRepository<TelegramBotConnection, Guid> connections,
        IStringEncryptionService encryption,
        IDataFilter dataFilter)
    {
        _connections = connections;
        _encryption = encryption;
        _dataFilter = dataFilter;
    }

    public virtual async Task<BotTelegramCredential?> FindAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        TelegramBotConnection? connection;
        using (_dataFilter.Disable<IMultiTenant>())
        {
            connection = await _connections.FindAsync(connectionId, cancellationToken: cancellationToken);
        }

        if (connection == null || !connection.IsEnabled)
        {
            return null;
        }

        var packed = _encryption.Decrypt(connection.EncryptedSecrets);
        if (!TelegramBotSecrets.TryUnpack(packed, out var token, out _) || string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        return new BotTelegramCredential
        {
            BindingId = connection.Id,
            TenantId = connection.TenantId,
            BotToken = token
        };
    }
}
