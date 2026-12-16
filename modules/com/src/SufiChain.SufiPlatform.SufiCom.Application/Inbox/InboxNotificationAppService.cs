using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Data;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Localization;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Application service for the current user's in-app notification inbox.
/// </summary>
[Authorize]
[RequiresFeature(SufiComFeatures.Names.Enable, SufiComFeatures.Names.Inbox)]
public class InboxNotificationAppService : SufiApplicationService, IInboxNotificationAppService
{
    private readonly IInboxNotificationRepository _notificationRepository;
    private readonly InboxNotificationManager _notificationManager;
    private readonly ITagRepository _tagRepository;

    public InboxNotificationAppService(
        IInboxNotificationRepository notificationRepository,
        InboxNotificationManager notificationManager,
        ITagRepository tagRepository)
    {
        _notificationRepository = notificationRepository;
        _notificationManager = notificationManager;
        _tagRepository = tagRepository;

        LocalizationResource = typeof(SufiComResource);
    }

    public virtual async Task<PagedResultDto<InboxNotificationDto>> GetListAsync(GetInboxInput input)
    {
        var criteria = new InboxNotificationSearchCriteria
        {
            UserId = CurrentUser.GetId(),
            OnlyUnread = input.OnlyUnread,
            Category = input.Category,
            Severity = input.Severity,
            Filter = input.Filter,
            SkipCount = input.SkipCount,
            MaxResultCount = input.MaxResultCount,
            Sorting = input.Sorting
        };

        using (UserTenantScope())
        {
            criteria.MaxResultCount = InboxFeedPresentation.CapPageSize(criteria.MaxResultCount);
            var totalCount = await _notificationRepository.GetCountByUserAsync(criteria);
            var notifications = await _notificationRepository.GetPagedByUserAsync(criteria);

            return new PagedResultDto<InboxNotificationDto>(
                totalCount,
                notifications.Select(MapToDto).ToList());
        }
    }

    public virtual async Task<InboxUnreadCountDto> GetUnreadCountAsync()
    {
        using (UserTenantScope())
        {
            var unreadCount = await _notificationRepository.GetUnreadCountAsync(CurrentUser.GetId());
            return new InboxUnreadCountDto { UnreadCount = unreadCount };
        }
    }

    public virtual async Task MarkAsReadAsync(Guid id)
    {
        using (UserTenantScope())
        {
            var notification = await GetOwnedNotificationAsync(id);
            await _notificationManager.MarkAsReadAsync(notification);
        }
    }

    public virtual async Task MarkAllAsReadAsync()
    {
        using (UserTenantScope())
        {
            await _notificationManager.MarkAllAsReadAsync(CurrentUser.GetId());
        }
    }

    [Authorize(SufiComPermissions.Inbox.Default)]
    public virtual async Task DeleteAsync(Guid id)
    {
        using (UserTenantScope())
        {
            var notification = await GetOwnedNotificationAsync(id);
            await _notificationRepository.DeleteAsync(notification, autoSave: true);
        }
    }

    public virtual async Task<List<InboxCategoryDto>> GetCategoriesAsync()
    {
        var tags = await _tagRepository.GetListByScopeAsync(InboxNotificationConsts.TagScope, CurrentTenant.Id);
        return tags
            .Select(t => new InboxCategoryDto
            {
                Id = t.Id,
                Name = t.Name,
                DisplayName = ResolveCategoryDisplayName(t.Name),
                Color = t.Color
            })
            .ToList();
    }

    /// <summary>
    /// Resolves a category label from seeded <c>InboxCategory:{slug}:DisplayName</c> texts,
    /// then soft-falls back to HelpDesk Ticketing <c>TicketEventType:{slug}</c> when present.
    /// </summary>
    protected virtual string ResolveCategoryDisplayName(string categoryName)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            return string.Empty;
        }

        var resolved = BusinessLocalizationHelper.ResolveText(
            StringLocalizerFactory,
            "SufiCom",
            BusinessLocalizationKeys.InboxCategoryDisplayName(categoryName),
            categoryName);

        if (!string.Equals(resolved, categoryName, StringComparison.Ordinal))
        {
            return resolved;
        }

        // Publishing modules (e.g. HelpDesk) may reuse event-type names as inbox categories
        // before InboxCategory business texts are seeded.
        using (CultureHelper.Use(CultureInfo.CurrentUICulture))
        {
            var ticketing = StringLocalizerFactory.CreateByResourceNameOrNull("Ticketing");
            if (ticketing == null)
            {
                return categoryName;
            }

            var key = $"TicketEventType:{categoryName}";
            LocalizedString localized = ticketing[key];
            if (!localized.ResourceNotFound
                && !string.IsNullOrWhiteSpace(localized.Value)
                && !string.Equals(localized.Value, key, StringComparison.Ordinal))
            {
                return localized.Value.Trim();
            }
        }

        return categoryName;
    }

    /// <summary>
    /// Loads a notification and ensures it belongs to the current user
    /// (unless the user has the ManageAll permission).
    /// </summary>
    protected virtual async Task<InboxNotification> GetOwnedNotificationAsync(Guid id)
    {
        var notification = await _notificationRepository.GetAsync(id);

        if (notification.UserId != CurrentUser.GetId() &&
            !await AuthorizationService.IsGrantedAsync(SufiComPermissions.Inbox.ManageAll))
        {
            throw new EntityNotFoundException(typeof(InboxNotification), id);
        }

        return notification;
    }

    private IDisposable UserTenantScope() =>
        CurrentTenant.Change(InboxUserTenantScope.ForSignedInUser(CurrentUser.TenantId));

    protected virtual InboxNotificationDto MapToDto(InboxNotification notification)
    {
        var dto = new InboxNotificationDto
        {
            Id = notification.Id,
            NotificationId = notification.NotificationId,
            Title = notification.Title,
            Body = notification.Body,
            Severity = notification.Severity,
            Category = notification.Category,
            Source = notification.Source,
            Url = notification.Url,
            IsRead = notification.IsRead,
            ReadTime = notification.ReadTime,
            CreationTime = notification.CreationTime
        };

        foreach (var extraProperty in notification.ExtraProperties)
        {
            dto.ExtraProperties[extraProperty.Key] = extraProperty.Value;
        }

        InboxTicketingNotificationPresentation.ApplyDisplay(dto, StringLocalizerFactory);
        InboxSaasNotificationPresentation.ApplyDisplay(dto, StringLocalizerFactory);
        return dto;
    }
}
