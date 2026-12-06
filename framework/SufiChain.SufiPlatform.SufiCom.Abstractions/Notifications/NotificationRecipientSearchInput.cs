namespace SufiChain.SufiPlatform.SufiCom.Notifications;

/// <summary>
/// Paged search for a <see cref="INotificationRecipientSource"/>.
/// </summary>
public class NotificationRecipientSearchInput
{
    public string? Keyword { get; set; }

    /// <summary>When set, keeps contacts that have (or lack) an invitation token.</summary>
    public bool? HasInvitation { get; set; }

    /// <summary>When set, keeps contacts that have (or have not) finished onboarding.</summary>
    public bool? IsOnboarded { get; set; }

    public int SkipCount { get; set; }

    public int MaxResultCount { get; set; } = 20;
}
