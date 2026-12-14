using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.Features;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Application service for querying unified channel message audits.
/// </summary>
[RequiresFeature(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Logs)]
public class MessageLogAppService : SufiApplicationService, IMessageLogAppService
{
    private readonly IChannelMessageAuditRepository _auditRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter _dataFilter;

    public MessageLogAppService(
        IChannelMessageAuditRepository auditRepository,
        ICurrentTenant currentTenant,
        IDataFilter dataFilter)
    {
        _auditRepository = auditRepository;
        _currentTenant = currentTenant;
        _dataFilter = dataFilter;

        LocalizationResource = typeof(SufiComResource);
    }

    [Authorize(SufiComPermissions.Admin.Logs.View)]
    public virtual async Task<PagedResultDto<MessageLogDto>> GetListAsync(GetMessageLogsInput input)
    {
        var canViewAllTenants = await AuthorizationService
            .IsGrantedAsync(SufiComPermissions.Admin.Logs.View);

        var shouldDisableFilter = canViewAllTenants && (_currentTenant.Id == null || input.TenantId.HasValue);

        if (shouldDisableFilter)
        {
            using (_dataFilter.Disable<IMultiTenant>())
            {
                return await GetLogsInternalAsync(input, input.TenantId);
            }
        }

        return await GetLogsInternalAsync(input, null);
    }

    [Authorize(SufiComPermissions.Admin.Logs.ViewDetails)]
    public virtual async Task<MessageLogDto> GetAsync(Guid id, MessageType messageType)
    {
        var canViewAllTenants = await AuthorizationService
            .IsGrantedAsync(SufiComPermissions.Admin.Logs.View);

        if (canViewAllTenants && _currentTenant.Id == null)
        {
            using (_dataFilter.Disable<IMultiTenant>())
            {
                return await GetLogByIdAsync(id, messageType);
            }
        }

        return await GetLogByIdAsync(id, messageType);
    }

    private async Task<MessageLogDto> GetLogByIdAsync(Guid id, MessageType messageType)
    {
        var audit = await _auditRepository.GetAsync(id);
        var expectedChannel = MapMessageType(messageType);

        if (audit.Channel != expectedChannel)
        {
            throw new BusinessException(SufiComDomainErrorCodes.UnsupportedMessageType)
                .WithData("MessageType", messageType);
        }

        return ObjectMapper.Map<ChannelMessageAudit, MessageLogDto>(audit);
    }

    private async Task<PagedResultDto<MessageLogDto>> GetLogsInternalAsync(
        GetMessageLogsInput input,
        Guid? specificTenantId)
    {
        var query = await _auditRepository.GetQueryableAsync();
        query = ApplyFilters(query, input, specificTenantId);

        var totalCount = await AsyncExecuter.CountAsync(query);

        if (!string.IsNullOrWhiteSpace(input.Sorting))
        {
            query = query.OrderBy(input.Sorting);
        }
        else
        {
            query = query.OrderByDescending(x => x.CreationTime);
        }

        query = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount);

        var logs = await AsyncExecuter.ToListAsync(query);
        var dtos = ObjectMapper.Map<List<ChannelMessageAudit>, List<MessageLogDto>>(logs);

        return new PagedResultDto<MessageLogDto>(totalCount, dtos);
    }

    private static IQueryable<ChannelMessageAudit> ApplyFilters(
        IQueryable<ChannelMessageAudit> query,
        GetMessageLogsInput input,
        Guid? specificTenantId)
    {
        if (specificTenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == specificTenantId.Value);
        }

        if (input.MessageType.HasValue)
        {
            query = query.Where(x => x.Channel == MapMessageType(input.MessageType.Value));
        }

        if (input.State.HasValue)
        {
            var states = MapDeliveryState(input.State.Value);
            query = query.Where(x => states.Contains(x.State));
        }

        if (input.Priority.HasValue)
        {
            query = query.Where(x => x.Priority == input.Priority.Value);
        }

        if (input.StartDate.HasValue)
        {
            query = query.Where(x => x.CreationTime >= input.StartDate.Value);
        }

        if (input.EndDate.HasValue)
        {
            query = query.Where(x => x.CreationTime <= input.EndDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(input.Phone))
        {
            query = query.Where(x => x.RecipientAddress != null && x.RecipientAddress.Contains(input.Phone));
        }

        if (!string.IsNullOrWhiteSpace(input.ProviderCode))
        {
            query = query.Where(x => x.ProviderCode == input.ProviderCode);
        }

        if (!string.IsNullOrWhiteSpace(input.TemplateKey))
        {
            query = query.Where(x => x.TemplateKey == input.TemplateKey);
        }

        if (!string.IsNullOrWhiteSpace(input.ExternalId))
        {
            query = query.Where(x => x.ExternalId != null && x.ExternalId.Contains(input.ExternalId));
        }

        if (!string.IsNullOrWhiteSpace(input.ContentSearch))
        {
            query = query.Where(x =>
                (x.RenderedContent != null && x.RenderedContent.Contains(input.ContentSearch)) ||
                (x.RenderedSubject != null && x.RenderedSubject.Contains(input.ContentSearch)));
        }

        return query;
    }

    private static NotificationChannels MapMessageType(MessageType messageType) => messageType switch
    {
        MessageType.Sms => NotificationChannels.Sms,
        MessageType.Voice => NotificationChannels.Voice,
        MessageType.Email => NotificationChannels.Email,
        MessageType.InApp => NotificationChannels.InApp,
        _ => throw new BusinessException(SufiComDomainErrorCodes.UnsupportedMessageType)
            .WithData("MessageType", messageType)
    };

    private static ChannelMessageAuditState[] MapDeliveryState(DeliveryState state) => state switch
    {
        DeliveryState.Queued => new[] { ChannelMessageAuditState.Queued },
        DeliveryState.Sending => new[] { ChannelMessageAuditState.Rendering, ChannelMessageAuditState.Sending },
        DeliveryState.Sent => new[] { ChannelMessageAuditState.Sent },
        DeliveryState.Delivered => new[] { ChannelMessageAuditState.Delivered },
        DeliveryState.Failed => new[] { ChannelMessageAuditState.Failed, ChannelMessageAuditState.Skipped },
        DeliveryState.Expired => new[] { ChannelMessageAuditState.Expired },
        _ => Array.Empty<ChannelMessageAuditState>()
    };
}
