using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;

public class NotificationPreferenceRowDto
{
    public string EventName { get; set; } = string.Empty;

    public TicketingNotificationChannels Channels { get; set; }

    public TicketingNotificationChannels EffectiveChannels { get; set; }

    public bool IsInherited { get; set; }

    public bool HasOverride { get; set; }
}

public class NotificationPreferenceMatrixDto
{
    public Guid? ProjectId { get; set; }

    public List<NotificationPreferenceRowDto> Rows { get; set; } = new();
}

public class GetNotificationPreferencesInput
{
    public Guid? ProjectId { get; set; }

    public bool TenantGlobalOnly { get; set; }
}

public class NotificationPreferenceRowInputDto
{
    public string EventName { get; set; } = string.Empty;

    public TicketingNotificationChannels Channels { get; set; }

    /// <summary>
    /// When true on a project-scoped save, removes the project override so the global default applies.
    /// </summary>
    public bool InheritFromGlobal { get; set; }
}

public class SaveNotificationPreferenceMatrixDto
{
    public Guid? ProjectId { get; set; }

    public List<NotificationPreferenceRowInputDto> Rows { get; set; } = new();
}
