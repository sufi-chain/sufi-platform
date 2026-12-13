namespace SufiChain.SufiPlatform.SufiCom.Blazor.Settings;

/// <summary>
/// Communications section of <c>/panel/admin/settings</c>.
/// Email, SMS and voice provider pages are tabs of this one section.
/// </summary>
public static class CommunicationsSettingsSection
{
    public const string Id = "communications";

    public const int Order = 120;

    public const string EmailTab = "email";

    public const string TicketEmailTab = "ticket-email";

    public const string SmsTab = "sms";

    public const string VoiceTab = "voice";

    public const string RetentionTab = "retention";
}
