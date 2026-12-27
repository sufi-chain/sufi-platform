using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

public class NotificationPreferenceAppService : SufiApplicationService, INotificationPreferenceAppService
{
    private readonly INotificationPreferenceRepository _repository;

    public NotificationPreferenceAppService(INotificationPreferenceRepository repository)
    {
        _repository = repository;
    }

    [Authorize(TicketingPermissions.ManageNotifications)]
    public virtual async Task<NotificationPreferenceMatrixDto> GetMatrixAsync(GetNotificationPreferencesInput input)
    {
        if (input.TenantGlobalOnly && input.ProjectId.HasValue)
        {
            throw new BusinessException(TicketingErrorCodes.InvalidNotificationPreferenceScope);
        }

        var scopeProjectId = input.TenantGlobalOnly ? null : input.ProjectId;
        if (scopeProjectId.HasValue)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, scopeProjectId);
        }

        var scopedRows = await _repository.GetListAsync(CurrentTenant.Id, scopeProjectId);
        var scopedMap = scopedRows.ToDictionary(x => x.EventName, StringComparer.Ordinal);

        Dictionary<string, NotificationPreference>? globalMap = null;
        if (scopeProjectId.HasValue)
        {
            var globalRows = await _repository.GetListAsync(CurrentTenant.Id, projectId: null);
            globalMap = globalRows.ToDictionary(x => x.EventName, StringComparer.Ordinal);
        }

        var matrix = new NotificationPreferenceMatrixDto
        {
            ProjectId = scopeProjectId,
            Rows = new List<NotificationPreferenceRowDto>()
        };

        foreach (var eventName in TicketingNotificationEventCatalog.All)
        {
            scopedMap.TryGetValue(eventName, out var scopedRow);
            NotificationPreference? globalRow = null;
            globalMap?.TryGetValue(eventName, out globalRow);

            var effective = ResolveEffectiveChannels(eventName, scopedRow, globalRow);
            var isInherited = scopeProjectId.HasValue && scopedRow == null;

            matrix.Rows.Add(new NotificationPreferenceRowDto
            {
                EventName = eventName,
                Channels = scopedRow?.Channels ?? effective,
                EffectiveChannels = effective,
                IsInherited = isInherited,
                HasOverride = scopedRow != null
            });
        }

        return matrix;
    }

    [Authorize(TicketingPermissions.ManageNotifications)]
    public virtual async Task SaveMatrixAsync(SaveNotificationPreferenceMatrixDto input)
    {
        var scopeProjectId = input.ProjectId;
        if (scopeProjectId.HasValue)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, scopeProjectId);
        }

        Dictionary<string, NotificationPreference>? globalMap = null;

        if (scopeProjectId.HasValue)
        {
            var globalRows = await _repository.GetListAsync(CurrentTenant.Id, projectId: null);
            globalMap = globalRows.ToDictionary(x => x.EventName, StringComparer.Ordinal);
        }

        foreach (var row in input.Rows)
        {
            if (!TicketingNotificationEventCatalog.IsKnown(row.EventName))
            {
                continue;
            }

            var existing = await _repository.FindAsync(CurrentTenant.Id, scopeProjectId, row.EventName);

            if (scopeProjectId.HasValue)
            {
                globalMap!.TryGetValue(row.EventName, out var globalRow);
                var globalEffective = ResolveEffectiveChannels(row.EventName, globalRow: globalRow);

                if (row.InheritFromGlobal || row.Channels == globalEffective)
                {
                    if (existing != null)
                    {
                        await _repository.DeleteAsync(existing);
                    }

                    continue;
                }
            }

            if (existing == null)
            {
                await _repository.InsertAsync(new NotificationPreference(
                    GuidGenerator.Create(),
                    CurrentTenant.Id,
                    row.EventName,
                    row.Channels,
                    scopeProjectId), autoSave: true);
            }
            else
            {
                existing.SetChannels(row.Channels);
                await _repository.UpdateAsync(existing);
            }
        }
    }

    [Authorize(TicketingPermissions.ManageNotifications)]
    public virtual async Task ResetMatrixAsync(Guid? projectId)
    {
        if (projectId.HasValue)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        }

        await _repository.DeleteByScopeAsync(CurrentTenant.Id, projectId);

        if (projectId == null)
        {
            await SeedDefaultsForTenantAsync(CurrentTenant.Id);
        }
    }

    internal static TicketingNotificationChannels ResolveEffectiveChannels(
        string eventName,
        NotificationPreference? scopedRow = null,
        NotificationPreference? globalRow = null)
    {
        if (scopedRow != null)
        {
            return scopedRow.Channels;
        }

        if (globalRow != null)
        {
            return globalRow.Channels;
        }

        return TicketingNotificationDefaultChannels.GetForEvent(eventName);
    }

    internal virtual async Task SeedDefaultsForTenantAsync(Guid? tenantId)
    {
        foreach (var eventName in TicketingNotificationEventCatalog.All)
        {
            var existing = await _repository.FindAsync(tenantId, projectId: null, eventName);
            if (existing != null)
            {
                continue;
            }

            await _repository.InsertAsync(new NotificationPreference(
                GuidGenerator.Create(),
                tenantId,
                eventName,
                TicketingNotificationDefaultChannels.GetForEvent(eventName)), autoSave: true);
        }
    }
}
