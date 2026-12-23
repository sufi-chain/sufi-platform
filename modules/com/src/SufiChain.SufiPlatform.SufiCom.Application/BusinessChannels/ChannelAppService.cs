using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Application.BusinessChannels;

[RequiresFeature(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Channels)]
[Authorize(SufiComPermissions.Admin.Channels.Default)]
public class ChannelAppService : SufiApplicationService, IChannelAppService
{
    private readonly IRepository<Channel, Guid> _channels;
    private readonly IRepository<ChannelConnector, Guid> _connectors;
    private readonly IRepository<OperatorQueue, Guid> _queues;
    private readonly IRepository<TelegramConnection, Guid> _telegramUsers;
    private readonly IRepository<TelegramBotConnection, Guid> _telegramBots;
    private readonly IEnumerable<IChannelExternalAccountCatalog> _catalogs;
    private readonly IOrganizationUnitRepository _organizationUnits;

    public ChannelAppService(
        IRepository<Channel, Guid> channels,
        IRepository<ChannelConnector, Guid> connectors,
        IRepository<OperatorQueue, Guid> queues,
        IRepository<TelegramConnection, Guid> telegramUsers,
        IRepository<TelegramBotConnection, Guid> telegramBots,
        IEnumerable<IChannelExternalAccountCatalog> catalogs,
        IOrganizationUnitRepository organizationUnits)
    {
        _channels = channels;
        _connectors = connectors;
        _queues = queues;
        _telegramUsers = telegramUsers;
        _telegramBots = telegramBots;
        _catalogs = catalogs;
        _organizationUnits = organizationUnits;
    }

    public virtual async Task<List<ChannelDto>> GetListAsync()
    {
        var channels = await _channels.GetListAsync();
        var options = await GetFormOptionsAsync();
        return channels
            .OrderBy(channel => channel.Name)
            .Select(channel => Map(channel, options))
            .ToList();
    }

    public virtual async Task<ChannelDto> GetAsync(Guid id)
    {
        var channel = await _channels.GetAsync(id);
        return Map(channel, await GetFormOptionsAsync());
    }

    public virtual async Task<ChannelFormOptionsDto> GetFormOptionsAsync()
    {
        var teams = await _organizationUnits.GetListAsync(sorting: nameof(OrganizationUnit.DisplayName));
        var queues = await _queues.GetListAsync();
        var bots = new List<ChannelOptionDto>();
        var botRepository = LazyServiceProvider.LazyGetService<IBotDefinitionRepository>();
        if (botRepository != null)
        {
            var definitions = await botRepository.GetListAsync();
            bots = definitions
                .OrderBy(bot => bot.Name)
                .Select(bot => new ChannelOptionDto { Id = bot.Id, Name = bot.Name })
                .ToList();
        }

        return new ChannelFormOptionsDto
        {
            Teams = teams
                .OrderBy(team => team.DisplayName)
                .Select(team => new ChannelOptionDto { Id = team.Id, Name = team.DisplayName })
                .ToList(),
            Queues = queues
                .OrderBy(queue => queue.Name)
                .Select(queue => new ChannelOptionDto { Id = queue.Id, Name = queue.Name })
                .ToList(),
            Bots = bots,
            TelegramUsers = (await _telegramUsers.GetListAsync())
                .OrderBy(connection => connection.DisplayName)
                .Select(connection => new ChannelOptionDto { Id = connection.Id, Name = connection.DisplayName })
                .ToList(),
            TelegramBots = (await _telegramBots.GetListAsync())
                .OrderBy(bot => bot.DisplayName)
                .Select(bot => new ChannelOptionDto
                {
                    Id = bot.Id,
                    Name = string.IsNullOrWhiteSpace(bot.BotUsername) ? bot.DisplayName : bot.DisplayName + " (@" + bot.BotUsername + ")"
                })
                .ToList(),
            LiveChatInboxes = await ListCatalogAsync(ChannelConnectorType.LiveChatInbox)
        };
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task<ChannelOptionDto> CreateQueueAsync(CreateOperatorQueueInput input)
    {
        var name = Check.NotNullOrWhiteSpace(input.Name, nameof(input.Name), ChannelConsts.MaxNameLength).Trim();
        var existing = await _queues.FirstOrDefaultAsync(queue => queue.Name == name);
        if (existing != null)
        {
            return new ChannelOptionDto { Id = existing.Id, Name = existing.Name };
        }

        var queue = new OperatorQueue(GuidGenerator.Create(), CurrentTenant.Id, name);
        await _queues.InsertAsync(queue, autoSave: true);
        return new ChannelOptionDto { Id = queue.Id, Name = queue.Name };
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task DeleteQueueAsync(Guid id)
    {
        var queue = await _queues.FindAsync(id);
        if (queue == null)
        {
            return;
        }

        foreach (var channel in OperatorQueueReferences.Unlink(await _channels.GetListAsync(), id))
        {
            await _channels.UpdateAsync(channel, autoSave: true);
        }

        await _queues.DeleteAsync(queue, autoSave: true);
    }

    [Authorize(SufiComPermissions.Admin.Channels.Create)]
    public virtual async Task<ChannelDto> CreateAsync(CreateChannelInput input)
    {
        await EnsureReferencesAsync(input.OwningTeamId, input.DefaultQueueId, input.BotId);
        var channel = new Channel(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.Name,
            input.OwningTeamId,
            input.DefaultQueueId,
            input.BotId,
            input.DisplayName,
            input.Signature);
        if (input.IsEnabled)
        {
            channel.Enable();
        }

        await _channels.InsertAsync(channel, autoSave: true);
        return Map(channel, await GetFormOptionsAsync());
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task<ChannelDto> UpdateAsync(Guid id, UpdateChannelInput input)
    {
        var channel = await _channels.GetAsync(id);
        await EnsureReferencesAsync(input.OwningTeamId, input.DefaultQueueId, input.BotId);
        channel.Update(
            input.Name,
            input.OwningTeamId,
            input.DefaultQueueId,
            input.BotId,
            input.DisplayName,
            input.Signature,
            input.IsEnabled);
        await _channels.UpdateAsync(channel, autoSave: true);
        return Map(channel, await GetFormOptionsAsync());
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task<ChannelDto> SetEnabledAsync(Guid id, bool isEnabled)
    {
        var channel = await _channels.GetAsync(id);
        if (isEnabled)
        {
            channel.Enable();
        }
        else
        {
            channel.Disable();
        }

        await _channels.UpdateAsync(channel, autoSave: true);
        return Map(channel, await GetFormOptionsAsync());
    }

    [Authorize(SufiComPermissions.Admin.Channels.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var channel = await _channels.GetAsync(id);
        foreach (var connector in channel.Connectors.ToList())
        {
            channel.Unbind(connector.Id);
        }

        await _channels.UpdateAsync(channel, autoSave: true);
        await _channels.DeleteAsync(channel);
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task<ChannelDto> BindAccountAsync(Guid id, BindChannelAccountInput input)
    {
        var channel = await _channels.GetAsync(id);
        var key = ChannelAccountKey.Normalize(input.ConnectorType, input.ExternalAccountKey);
        await EnsureAccountExistsAsync(input.ConnectorType, key);
        var taken = await _connectors.FirstOrDefaultAsync(connector =>
            connector.ConnectorType == input.ConnectorType && connector.ExternalAccountKey == key);
        if (taken != null && taken.ChannelId != channel.Id)
        {
            throw new BusinessException(SufiComDomainErrorCodes.ExternalAccountAlreadyBound);
        }

        if (taken == null)
        {
            channel.Bind(GuidGenerator.Create(), input.ConnectorType, key, new ChannelAccountRegistry());
            await _channels.UpdateAsync(channel, autoSave: true);
        }

        return Map(channel, await GetFormOptionsAsync());
    }

    [Authorize(SufiComPermissions.Admin.Channels.Edit)]
    public virtual async Task<ChannelDto> UnbindAccountAsync(Guid id, Guid connectorId)
    {
        var channel = await _channels.GetAsync(id);
        channel.Unbind(connectorId);
        await _channels.UpdateAsync(channel, autoSave: true);
        return Map(channel, await GetFormOptionsAsync());
    }

    protected virtual async Task EnsureReferencesAsync(Guid? owningTeamId, Guid? defaultQueueId, Guid? botId)
    {
        if (owningTeamId is Guid teamId && teamId != Guid.Empty)
        {
            var team = await _organizationUnits.FindAsync(teamId);
            if (team == null)
            {
                throw new BusinessException(SufiComDomainErrorCodes.OwningTeamNotFound);
            }

            ChannelOwnership.Ensure(team.TenantId, CurrentTenant.Id, SufiComDomainErrorCodes.OwningTeamNotFound);
        }

        if (defaultQueueId is Guid queueId && queueId != Guid.Empty)
        {
            var queue = await _queues.FindAsync(queueId);
            if (queue == null)
            {
                throw new BusinessException(SufiComDomainErrorCodes.DefaultQueueNotFound);
            }

            ChannelOwnership.Ensure(queue.TenantId, CurrentTenant.Id, SufiComDomainErrorCodes.DefaultQueueNotFound);
        }

        if (botId is Guid selectedBotId && selectedBotId != Guid.Empty)
        {
            var botRepository = LazyServiceProvider.LazyGetService<IBotDefinitionRepository>();
            var bot = botRepository == null ? null : await botRepository.FindAsync(selectedBotId);
            if (bot == null)
            {
                throw new BusinessException(SufiComDomainErrorCodes.ChannelBotNotFound);
            }

            ChannelOwnership.Ensure(bot.TenantId, CurrentTenant.Id, SufiComDomainErrorCodes.ChannelBotNotFound);
        }
    }

    protected virtual ChannelDto Map(Channel channel, ChannelFormOptionsDto options)
    {
        return new ChannelDto
        {
            Id = channel.Id,
            Name = channel.Name,
            OwningTeamId = channel.OwningTeamId,
            OwningTeamName = FindName(options.Teams, channel.OwningTeamId),
            DefaultQueueId = channel.DefaultQueueId,
            DefaultQueueName = FindName(options.Queues, channel.DefaultQueueId),
            BotId = channel.BotId,
            BotName = FindName(options.Bots, channel.BotId),
            DisplayName = channel.DisplayName,
            Signature = channel.Signature,
            IsEnabled = channel.IsEnabled,
            Connectors = channel.Connectors
                .OrderBy(connector => connector.ConnectorType)
                .ThenBy(connector => connector.ExternalAccountKey)
                .Select(connector => new ChannelConnectorDto
                {
                    Id = connector.Id,
                    ConnectorType = connector.ConnectorType,
                    ExternalAccountKey = connector.ExternalAccountKey
                })
                .ToList()
        };
    }

    protected virtual async Task<List<ChannelOptionDto>> ListCatalogAsync(ChannelConnectorType connectorType)
    {
        var catalog = _catalogs.FirstOrDefault(item => item.ConnectorType == connectorType);
        if (catalog == null)
        {
            return new List<ChannelOptionDto>();
        }

        return await catalog.ListAsync();
    }

    protected virtual async Task EnsureAccountExistsAsync(ChannelConnectorType connectorType, string key)
    {
        if (connectorType == ChannelConnectorType.TelegramUser)
        {
            if (!Guid.TryParse(key, out var connectionId) || await _telegramUsers.FindAsync(connectionId) == null)
            {
                throw new BusinessException(SufiComDomainErrorCodes.ExternalAccountNotFound);
            }

            return;
        }

        if (connectorType == ChannelConnectorType.TelegramBot)
        {
            if (!Guid.TryParse(key, out var botId) || await _telegramBots.FindAsync(botId) == null)
            {
                throw new BusinessException(SufiComDomainErrorCodes.ExternalAccountNotFound);
            }

            return;
        }

        var catalog = _catalogs.FirstOrDefault(item => item.ConnectorType == connectorType);
        if (catalog != null && !await catalog.ExistsAsync(key))
        {
            throw new BusinessException(SufiComDomainErrorCodes.ExternalAccountNotFound);
        }
    }

    private static string? FindName(IEnumerable<ChannelOptionDto> options, Guid? id)
    {
        if (id is null || id == Guid.Empty)
        {
            return null;
        }

        return options.FirstOrDefault(option => option.Id == id)?.Name;
    }
}
