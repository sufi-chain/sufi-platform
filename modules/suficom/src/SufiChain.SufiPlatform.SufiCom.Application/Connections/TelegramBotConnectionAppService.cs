using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Application.Connections;

[RequiresFeature(SufiComFeatures.Names.Enable, SufiComFeatures.Names.TelegramChannel)]
[Authorize(SufiComPermissions.Admin.Channels.Default)]
public class TelegramBotConnectionAppService : SufiApplicationService, ITelegramBotConnectionAppService
{
    private readonly IRepository<TelegramBotConnection, Guid> _connections;
    private readonly IRepository<ChannelConnector, Guid> _connectors;
    private readonly IStringEncryptionService _encryption;

    public TelegramBotConnectionAppService(
        IRepository<TelegramBotConnection, Guid> connections,
        IRepository<ChannelConnector, Guid> connectors,
        IStringEncryptionService encryption)
    {
        _connections = connections;
        _connectors = connectors;
        _encryption = encryption;
    }

    public virtual async Task<List<TelegramBotConnectionDto>> GetListAsync()
    {
        var connections = await _connections.GetListAsync();
        return connections
            .OrderBy(connection => connection.DisplayName)
            .Select(Map)
            .ToList();
    }

    public virtual async Task<TelegramBotConnectionDto> GetAsync(Guid id)
    {
        return Map(await _connections.GetAsync(id));
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task<TelegramBotConnectionDto> CreateAsync(CreateTelegramBotConnectionInput input)
    {
        var token = RequireToken(input.BotToken);
        var secret = TelegramBotSecrets.CreateWebhookSecret();
        var username = await ReadUserNameAsync(token);
        var connection = new TelegramBotConnection(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.DisplayName,
            Protect(token, secret));
        connection.SetBotUsername(username);
        if (input.IsEnabled)
        {
            connection.Enable();
        }

        await _connections.InsertAsync(connection, autoSave: true);
        if (connection.IsEnabled)
        {
            await TryConfigureWebhookAsync(connection, token, secret, deleteOnFailure: true);
        }

        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task<TelegramBotConnectionDto> UpdateAsync(Guid id, UpdateTelegramBotConnectionInput input)
    {
        var connection = await _connections.GetAsync(id);
        connection.SetDisplayName(input.DisplayName);
        var secrets = Unprotect(connection);
        var token = string.IsNullOrWhiteSpace(input.BotToken) ? secrets.Token : input.BotToken.Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramBotTokenRequired);
        }

        var secret = secrets.Secret ?? TelegramBotSecrets.CreateWebhookSecret();
        if (!string.IsNullOrWhiteSpace(input.BotToken))
        {
            secret = TelegramBotSecrets.CreateWebhookSecret();
            connection.SetBotUsername(await ReadUserNameAsync(token));
            connection.SetEncryptedSecrets(Protect(token, secret));
        }

        if (input.IsEnabled)
        {
            connection.Enable();
        }
        else
        {
            connection.Disable();
        }

        await _connections.UpdateAsync(connection, autoSave: true);
        if (connection.IsEnabled)
        {
            await TryConfigureWebhookAsync(connection, token, secret, deleteOnFailure: false);
        }
        else
        {
            await TryDeleteWebhookAsync(token);
        }

        return Map(connection);
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task SetEnabledAsync(Guid id, bool isEnabled)
    {
        var connection = await _connections.GetAsync(id);
        var secrets = Unprotect(connection);
        if (string.IsNullOrWhiteSpace(secrets.Token))
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramBotTokenRequired);
        }

        if (isEnabled)
        {
            connection.Enable();
        }
        else
        {
            connection.Disable();
        }

        await _connections.UpdateAsync(connection, autoSave: true);
        if (connection.IsEnabled)
        {
            await TryConfigureWebhookAsync(connection, secrets.Token, secrets.Secret ?? TelegramBotSecrets.CreateWebhookSecret(), deleteOnFailure: false);
        }
        else
        {
            await TryDeleteWebhookAsync(secrets.Token);
        }
    }

    [Authorize(SufiComPermissions.Admin.Channels.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var connection = await _connections.FindAsync(id);
        if (connection == null)
        {
            return;
        }

        var secrets = Unprotect(connection);
        if (!string.IsNullOrWhiteSpace(secrets.Token))
        {
            await TryDeleteWebhookAsync(secrets.Token);
        }

        var key = id.ToString("D");
        var bindings = await _connectors.GetListAsync(connector =>
            connector.ConnectorType == ChannelConnectorType.TelegramBot && connector.ExternalAccountKey == key);
        foreach (var binding in bindings)
        {
            await _connectors.DeleteAsync(binding);
        }

        await _connections.DeleteAsync(connection, autoSave: true);
    }

    protected virtual async Task<string?> ReadUserNameAsync(string token)
    {
        var api = LazyServiceProvider.LazyGetService<ITelegramBotApiClient>();
        if (api == null)
        {
            return null;
        }

        try
        {
            var raw = await api.CallAsync(token, "getMe", "{}");
            if (!TelegramBotChannelConnector.IsOk(raw))
            {
                throw new BusinessException(SufiComDomainErrorCodes.TelegramBotRejected);
            }

            return TelegramBotSecrets.ReadUserName(raw);
        }
        catch (BusinessException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramBotRejected);
        }
    }

    protected virtual async Task TryConfigureWebhookAsync(
        TelegramBotConnection connection,
        string token,
        string secret,
        bool deleteOnFailure)
    {
        var setup = LazyServiceProvider.LazyGetService<ITelegramWebhookSetupService>();
        if (setup == null)
        {
            return;
        }

        try
        {
            await setup.SetWebhookAsync(new TelegramWebhookSetupRequest
            {
                BindingId = connection.Id,
                TenantId = connection.TenantId,
                BotToken = token,
                WebhookSecret = secret
            });
        }
        catch (Exception)
        {
            if (deleteOnFailure)
            {
                await _connections.DeleteAsync(connection, autoSave: true);
            }

            throw new BusinessException(SufiComDomainErrorCodes.TelegramBotRejected);
        }
    }

    protected virtual async Task TryDeleteWebhookAsync(string token)
    {
        var api = LazyServiceProvider.LazyGetService<ITelegramBotApiClient>();
        if (api == null)
        {
            return;
        }

        try
        {
            await api.CallAsync(token, "deleteWebhook", "{}");
        }
        catch (Exception)
        {
            // The row is already disabled or deleted. A missed deleteWebhook must not keep the token in a log.
        }
    }

    protected virtual string Protect(string token, string secret)
    {
        var encrypted = _encryption.Encrypt(TelegramBotSecrets.Pack(token, secret));
        if (string.IsNullOrWhiteSpace(encrypted))
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramBotRejected);
        }

        return encrypted;
    }

    protected virtual (string? Token, string? Secret) Unprotect(TelegramBotConnection connection)
    {
        var packed = _encryption.Decrypt(connection.EncryptedSecrets);
        return TelegramBotSecrets.TryUnpack(packed, out var token, out var secret)
            ? (token, secret)
            : (null, null);
    }

    protected virtual string RequireToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new BusinessException(SufiComDomainErrorCodes.TelegramBotTokenRequired);
        }

        return token.Trim();
    }

    protected virtual TelegramBotConnectionDto Map(TelegramBotConnection connection)
    {
        return new TelegramBotConnectionDto
        {
            Id = connection.Id,
            DisplayName = connection.DisplayName,
            BotUsername = connection.BotUsername,
            IsEnabled = connection.IsEnabled,
            HasToken = !string.IsNullOrWhiteSpace(connection.EncryptedSecrets)
        };
    }
}
