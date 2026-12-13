using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Communication.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Composes and sends multi-channel notifications through the platform
/// <see cref="INotificationPublisher"/> pipeline, and exposes aggregate
/// delivery/receipt statistics for the admin dashboard.
/// </summary>
[Authorize(SufiComPermissions.Admin.Notifications.Default)]
public class NotificationComposerAppService : SufiApplicationService, INotificationComposerAppService
{
    private readonly INotificationPublisher _notificationPublisher;
    private readonly IMessageTemplateAppService _templateAppService;
    private readonly IChannelMessageStatsDailyRepository _statsRepository;
    private readonly IChannelMessageAuditRepository _auditRepository;
    private readonly IInboxNotificationRepository _inboxNotificationRepository;
    private readonly IEnumerable<INotificationRecipientSource> _recipientSources;
    private readonly IDistributedEventBus _distributedEventBus;

    public NotificationComposerAppService(
        INotificationPublisher notificationPublisher,
        IMessageTemplateAppService templateAppService,
        IChannelMessageStatsDailyRepository statsRepository,
        IChannelMessageAuditRepository auditRepository,
        IInboxNotificationRepository inboxNotificationRepository,
        IEnumerable<INotificationRecipientSource> recipientSources,
        IDistributedEventBus distributedEventBus)
    {
        _notificationPublisher = notificationPublisher;
        _templateAppService = templateAppService;
        _statsRepository = statsRepository;
        _auditRepository = auditRepository;
        _inboxNotificationRepository = inboxNotificationRepository;
        _recipientSources = recipientSources;
        _distributedEventBus = distributedEventBus;

        LocalizationResource = typeof(SufiComResource);
        ObjectMapperContext = typeof(SufiComApplicationModule);
    }

    [Authorize(SufiComPermissions.Admin.Notifications.Send)]
    public virtual async Task<SendNotificationResultDto> SendAsync(SendNotificationInput input)
    {
        ValidateSendInput(input);

        var notificationId = Guid.NewGuid();
        var source = string.IsNullOrWhiteSpace(input.Source) ? "SufiCom.Admin" : input.Source;
        var channels = input.Channels;
        var recipients = input.Recipients
            .Select(r => new NotificationRecipient
            {
                UserId = r.UserId,
                Email = r.Email,
                PhoneNumber = r.PhoneNumber,
                DisplayName = r.DisplayName,
                ContactId = r.ContactId,
                TelegramUserId = r.TelegramUserId,
                FirstName = r.FirstName,
                Surname = r.Surname
            })
            .ToList();
        var templateData = MergeSingleRecipientNames(input.TemplateData, recipients);

        if (input.ToAllUsers && channels.HasFlag(NotificationChannels.InApp))
        {
            await _notificationPublisher.PublishAsync(new InboxNotificationEto
            {
                Id = GuidGenerator.Create(),
                OccurredAt = Clock.Now,
                NotificationId = notificationId,
                TenantId = CurrentTenant.Id,
                ToAllUsers = true,
                Title = input.Title ?? input.TemplateName ?? "Notification",
                Body = input.Body,
                Severity = (InboxNotificationSeverity)input.Severity,
                Category = input.Category,
                Source = source,
                Url = input.Url,
                Data = ExtractStringData(templateData)
            });

            channels &= ~NotificationChannels.InApp;
        }

        var publishedChannels = NotificationChannels.None;
        var inAppCount = 0;
        var emailCount = 0;
        var smsCount = 0;
        var voiceCount = 0;

        foreach (var channel in NotificationComposerFanOut.Split(channels))
        {
            var templateName = NotificationComposerFanOut.ResolveTemplate(input, channel);
            var envelope = new NotificationEnvelope
            {
                NotificationId = notificationId,
                TenantId = CurrentTenant.Id,
                Source = source,
                Category = input.Category ?? string.Empty,
                Culture = input.Culture,
                Channels = channel,
                Recipients = recipients,
                TemplateName = templateName,
                TemplateData = templateName == null ? null : templateData,
                InboxTitle = input.Title ?? templateName ?? input.TemplateName ?? "Notification",
                InboxBody = input.Body,
                Severity = input.Severity,
                Url = input.Url
            };

            await _notificationPublisher.PublishAsync(envelope);
            publishedChannels |= channel;

            if (channel == NotificationChannels.InApp)
            {
                inAppCount = recipients.Count(r => r.UserId.HasValue);
            }
            else if (channel == NotificationChannels.Email)
            {
                emailCount = recipients
                    .Where(r => !string.IsNullOrWhiteSpace(r.Email))
                    .Select(r => r.Email!)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();
            }
            else if (channel == NotificationChannels.Sms)
            {
                smsCount = DistinctPhones(recipients).Count;
            }
            else if (channel == NotificationChannels.Voice)
            {
                voiceCount = DistinctPhones(recipients).Count;
            }
        }

        var telegramCount = 0;
        if (input.Channels.HasFlag(NotificationChannels.Telegram))
        {
            telegramCount = await PublishTelegramAsync(input, recipients, notificationId, source);
            if (telegramCount > 0)
            {
                publishedChannels |= NotificationChannels.Telegram;
            }
        }

        if (input.ToAllUsers)
        {
            publishedChannels |= NotificationChannels.InApp;
        }

        return new SendNotificationResultDto
        {
            NotificationId = notificationId,
            PublishedChannels = publishedChannels,
            InAppRecipientCount = inAppCount,
            EmailRecipientCount = emailCount,
            SmsRecipientCount = smsCount,
            VoiceRecipientCount = voiceCount,
            TelegramRecipientCount = telegramCount,
            ToAllUsers = input.ToAllUsers
        };
    }

    public virtual async Task<List<string>> GetRecipientSourceNamesAsync()
    {
        var names = new List<string>();
        foreach (var source in _recipientSources)
        {
            if (await source.IsAvailableAsync())
            {
                names.Add(source.Name);
            }
        }

        return names;
    }

    public virtual async Task<NotificationRecipientSearchResult> SearchRecipientsAsync(SearchNotificationRecipientsInput input)
    {
        var source = _recipientSources.FirstOrDefault(x =>
            string.Equals(x.Name, input.SourceName, StringComparison.OrdinalIgnoreCase));
        if (source == null || !await source.IsAvailableAsync())
        {
            return new NotificationRecipientSearchResult();
        }

        return await source.SearchAsync(input);
    }

    public virtual async Task<NotificationPreviewDto> PreviewAsync(NotificationPreviewInput input)
    {
        var renderInput = new RenderTemplateInput
        {
            TemplateKey = input.TemplateName,
            Data = input.TemplateData ?? new Dictionary<string, object>(),
            Culture = input.Culture
        };

        var output = await _templateAppService.PreviewAsync(renderInput);

        return new NotificationPreviewDto
        {
            RenderedContent = output.RenderedContent,
            TemplateKey = output.TemplateKey,
            Culture = output.Culture,
            CharacterCount = output.CharacterCount,
            HasMissingVariables = output.HasMissingVariables,
            MissingVariables = (output.MissingVariables ?? Array.Empty<string>()).ToList(),
            SubjectPreview = output.SubjectPreview,
            PlainTextPreview = output.PlainTextPreview
        };
    }

    [Authorize(SufiComPermissions.Admin.Notifications.View)]
    public virtual async Task<NotificationDashboardDto> GetDashboardAsync(NotificationDashboardInput input)
    {
        var summaries = await _statsRepository.SumByChannelAsync(
            CurrentTenant.Id,
            input.StartDate,
            input.EndDate);

        var dto = new NotificationDashboardDto
        {
            TotalInAppReceived = GetChannelMetric(summaries, NotificationChannels.InApp, x => x.DeliveredCount),
            TotalSmsSent = GetChannelMetric(summaries, NotificationChannels.Sms, x => x.SentCount),
            TotalSmsDelivered = GetChannelMetric(summaries, NotificationChannels.Sms, x => x.DeliveredCount),
            TotalSmsFailed = GetChannelMetric(summaries, NotificationChannels.Sms, x => x.FailedCount + x.SkippedCount),
            TotalVoiceSent = GetChannelMetric(summaries, NotificationChannels.Voice, x => x.SentCount),
            TotalVoiceDelivered = GetChannelMetric(summaries, NotificationChannels.Voice, x => x.DeliveredCount),
            TotalVoiceFailed = GetChannelMetric(summaries, NotificationChannels.Voice, x => x.FailedCount + x.SkippedCount),
            Channels = BuildChannelStats(summaries),
            RecentActivity = await LoadRecentInAppActivityAsync(input)
        };

        if (CurrentUser.Id.HasValue)
        {
            dto.TotalInAppUnread = await _inboxNotificationRepository.GetUnreadCountAsync(CurrentUser.Id.Value);
        }
        else
        {
            dto.TotalInAppUnread = await AsyncExecuter.CountAsync(
                (await _inboxNotificationRepository.GetQueryableAsync()).Where(x => !x.IsRead));
        }

        return dto;
    }

    private void ValidateSendInput(SendNotificationInput input)
    {
        if (input.Channels == NotificationChannels.None)
        {
            throw new ArgumentException("At least one channel must be selected.");
        }

        if (!input.ToAllUsers && (input.Recipients == null || input.Recipients.Count == 0))
        {
            throw new ArgumentException("At least one recipient is required unless broadcasting to all users.");
        }

        if (!NotificationComposerFanOut.HasSendableContent(input))
        {
            throw new ArgumentException("Either a template or literal title/body must be provided.");
        }

        var emailErrors = NotificationEmailRules.Validate(input, key => L[key].Value).ToList();
        if (emailErrors.Count > 0)
        {
            throw new AbpValidationException(emailErrors[0].ErrorMessage ?? NotificationEmailRules.RequiredKey, emailErrors);
        }
    }

    private async Task<int> PublishTelegramAsync(
        SendNotificationInput input,
        List<NotificationRecipient> recipients,
        Guid notificationId,
        string source)
    {
        var templateName = NotificationComposerFanOut.ResolveTemplate(input, NotificationChannels.Telegram);
        var count = 0;
        foreach (var recipient in recipients.Where(r => !string.IsNullOrWhiteSpace(r.TelegramUserId)))
        {
            var body = input.Body ?? string.Empty;
            if (templateName != null)
            {
                var data = new Dictionary<string, object>(input.TemplateData ?? new Dictionary<string, object>());
                data["displayName"] = recipient.DisplayName ?? string.Empty;
                data["firstName"] = recipient.FirstName ?? string.Empty;
                data["surname"] = recipient.Surname ?? string.Empty;
                var rendered = await _templateAppService.PreviewAsync(new RenderTemplateInput
                {
                    TemplateKey = templateName,
                    Data = data,
                    Culture = input.Culture
                });
                body = string.IsNullOrWhiteSpace(rendered.PlainTextPreview)
                    ? rendered.RenderedContent
                    : rendered.PlainTextPreview;
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                continue;
            }

            await _distributedEventBus.PublishAsync(new SendTelegramNotificationEto
            {
                NotificationId = notificationId,
                TenantId = CurrentTenant.Id,
                Source = source,
                Category = input.Category ?? string.Empty,
                Culture = input.Culture,
                ContactId = recipient.ContactId ?? Guid.Empty,
                TelegramUserId = recipient.TelegramUserId!.Trim(),
                DisplayName = recipient.DisplayName,
                Body = body,
                TemplateName = templateName
            });
            count++;
        }

        return count;
    }

    private static Dictionary<string, object> MergeSingleRecipientNames(
        Dictionary<string, object>? templateData,
        IReadOnlyList<NotificationRecipient> recipients)
    {
        var data = templateData == null
            ? new Dictionary<string, object>()
            : new Dictionary<string, object>(templateData);
        if (recipients.Count != 1)
        {
            return data;
        }

        var recipient = recipients[0];
        PutIfMissing(data, "displayName", recipient.DisplayName);
        PutIfMissing(data, "firstName", recipient.FirstName);
        PutIfMissing(data, "surname", recipient.Surname);
        return data;
    }

    private static void PutIfMissing(Dictionary<string, object> data, string key, string? value)
    {
        if (data.Keys.Any(existing => string.Equals(existing, key, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        data[key] = value ?? string.Empty;
    }

    private static List<string> DistinctPhones(IEnumerable<NotificationRecipient> recipients)
    {
        return recipients
            .Where(r => !string.IsNullOrWhiteSpace(r.PhoneNumber))
            .Select(r => r.PhoneNumber!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Dictionary<string, string> ExtractStringData(Dictionary<string, object>? data)
    {
        if (data == null || data.Count == 0)
        {
            return new Dictionary<string, string>();
        }

        return data.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value?.ToString() ?? string.Empty);
    }

    private async Task<List<NotificationActivityDto>> LoadRecentInAppActivityAsync(NotificationDashboardInput input)
    {
        var query = await _auditRepository.GetQueryableAsync();
        query = query.Where(x => x.Channel == NotificationChannels.InApp);

        if (input.StartDate.HasValue)
        {
            query = query.Where(x => x.CreationTime >= input.StartDate.Value);
        }

        if (input.EndDate.HasValue)
        {
            query = query.Where(x => x.CreationTime < input.EndDate.Value);
        }

        return await AsyncExecuter.ToListAsync(query
            .OrderByDescending(x => x.CreationTime)
            .Take(10)
            .Select(x => new NotificationActivityDto
            {
                Id = x.Id,
                NotificationId = x.NotificationId,
                Title = x.RenderedSubject ?? string.Empty,
                Category = x.Category,
                Source = x.Source,
                Severity = InboxNotificationSeverity.Info,
                IsRead = false,
                CreationTime = x.CreationTime
            }));
    }

    private static long GetChannelMetric(
        IReadOnlyList<ChannelMessageStatsSummary> summaries,
        NotificationChannels channel,
        Func<ChannelMessageStatsSummary, long> selector)
    {
        var summary = summaries.FirstOrDefault(x => x.Channel == channel);
        return summary == null ? 0 : selector(summary);
    }

    private static List<NotificationChannelStatDto> BuildChannelStats(IReadOnlyList<ChannelMessageStatsSummary> summaries)
    {
        return new List<NotificationChannelStatDto>
        {
            BuildChannelStat(summaries, NotificationChannels.InApp),
            BuildChannelStat(summaries, NotificationChannels.Sms),
            BuildChannelStat(summaries, NotificationChannels.Voice),
            BuildChannelStat(summaries, NotificationChannels.Email)
        };
    }

    private static NotificationChannelStatDto BuildChannelStat(
        IReadOnlyList<ChannelMessageStatsSummary> summaries,
        NotificationChannels channel)
    {
        var summary = summaries.FirstOrDefault(x => x.Channel == channel);
        if (summary == null)
        {
            return new NotificationChannelStatDto
            {
                Channel = channel.ToString(),
                Sent = 0,
                Received = 0,
                Failed = 0
            };
        }

        var sent = channel == NotificationChannels.InApp ? summary.DeliveredCount : summary.SentCount;
        var received = channel == NotificationChannels.InApp ? summary.DeliveredCount : summary.DeliveredCount;
        var failed = summary.FailedCount + summary.SkippedCount;

        return new NotificationChannelStatDto
        {
            Channel = channel.ToString(),
            Sent = sent,
            Received = received,
            Failed = failed
        };
    }
}
