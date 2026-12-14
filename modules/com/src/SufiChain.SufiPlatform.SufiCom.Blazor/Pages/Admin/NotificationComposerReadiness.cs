using SufiChain.SufiPlatform.SufiCom.Notifications;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

public readonly record struct NotificationComposerState(
    bool UseTemplate,
    bool HasTemplate,
    bool HasTitle,
    bool HasBody,
    bool HasChannel,
    bool ToAllUsers,
    bool UseInApp,
    bool HasRecipient,
    bool HasEmailError)
{
    public bool HasContent => UseTemplate ? HasTemplate : HasTitle || HasBody;

    public bool HasAudience => (ToAllUsers && UseInApp) || HasRecipient;
}

public static class NotificationComposerReadiness
{
    public const string NeedChannel = "NotificationComposer:NeedChannel";
    public const string NeedTemplate = "NotificationComposer:NeedTemplate";
    public const string NeedTitleOrBody = "NotificationComposer:NeedTitleOrBody";
    public const string NeedRecipient = "NotificationComposer:NeedRecipient";
    public const string PreviewIsTemplateOnly = "NotificationComposer:PreviewIsTemplateOnly";

    public static bool CanSend(NotificationComposerState state) =>
        state.HasChannel && state.HasContent && state.HasAudience && !state.HasEmailError;

    public static IReadOnlyList<string> MissingRequirements(NotificationComposerState state)
    {
        var missing = new List<string>();
        if (!state.HasChannel)
        {
            missing.Add(NeedChannel);
        }

        if (state.UseTemplate && !state.HasTemplate)
        {
            missing.Add(NeedTemplate);
        }

        if (!state.UseTemplate && !state.HasTitle && !state.HasBody)
        {
            missing.Add(NeedTitleOrBody);
        }

        if (!state.HasAudience)
        {
            missing.Add(NeedRecipient);
        }

        if (!state.UseTemplate)
        {
            missing.Add(PreviewIsTemplateOnly);
        }

        return missing;
    }
}

/// <summary>
/// How many selected recipients lack the address for a checked channel.
/// Empty rows are ignored.
/// </summary>
public static class NotificationAudienceGaps
{
    public static NotificationAudienceGapCount Count(
        IEnumerable<NotificationRecipientInput> recipients,
        bool email,
        bool phone,
        bool inApp,
        bool telegram)
    {
        var rows = recipients.Where(HasAnyAddress).ToList();
        return new NotificationAudienceGapCount(
            rows.Count,
            email ? rows.Count(row => string.IsNullOrWhiteSpace(row.Email)) : 0,
            phone ? rows.Count(row => string.IsNullOrWhiteSpace(row.PhoneNumber)) : 0,
            inApp ? rows.Count(row => !row.UserId.HasValue) : 0,
            telegram ? rows.Count(row => string.IsNullOrWhiteSpace(row.TelegramUserId)) : 0);
    }

    private static bool HasAnyAddress(NotificationRecipientInput recipient)
    {
        return recipient.UserId.HasValue
               || recipient.ContactId.HasValue
               || !string.IsNullOrWhiteSpace(recipient.Email)
               || !string.IsNullOrWhiteSpace(recipient.PhoneNumber)
               || !string.IsNullOrWhiteSpace(recipient.TelegramUserId);
    }
}

public readonly record struct NotificationAudienceGapCount(
    int Total,
    int MissingEmail,
    int MissingPhone,
    int MissingUser,
    int MissingTelegram);
