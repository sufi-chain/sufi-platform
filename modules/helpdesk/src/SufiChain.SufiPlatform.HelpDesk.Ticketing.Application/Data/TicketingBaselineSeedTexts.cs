namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Data;

/// <summary>
/// Stable Farsi display names / labels for idempotent ticketing baseline seeding.
/// </summary>
public static class TicketingBaselineSeedTexts
{
    public const string SlaCalendarName = "ساعات کاری مدیریت خدمات و گردش کار";

    public const string StandardSlaPolicyName = "توافق‌نامه سطح خدمت استاندارد";
    public const string ExpressSlaPolicyName = "توافق‌نامه سطح خدمت سریع";

    public const string OuSupportL1 = "پشتیبانی سطح ۱";
    public const string OuSupportL2 = "پشتیبانی سطح ۲";
    public const string OuEscalations = "ارجاع و تشدید";

    public const string QueueSupportL1 = "صف پشتیبانی سطح ۱";
    public const string QueueSupportL2 = "صف پشتیبانی سطح ۲";
    public const string QueueEscalations = "صف ارجاع و تشدید";

    public const string RoutingDefaultL1 = "پیش‌فرض به پشتیبانی سطح ۱";
    public const string RoutingTemplateL2 = "قالب به پشتیبانی سطح ۲";
    public const string RoutingTemplateEscalations = "قالب به ارجاع و تشدید";

    public const string PriorityVip = "درخواست‌کننده VIP ← بحرانی";
    public const string PriorityUrgentKeyword = "کلیدواژه «فوری» ← فوری";
    public const string PriorityOutageKeyword = "کلیدواژه «قطعی» ← بحرانی";
    public const string PriorityPhoneChannel = "کانال تلفن ← بالا";

    /// <summary>Keyword matched in ticket subject/description for outage-style urgency.</summary>
    public const string OutageKeywordMatchValue = "قطعی";

    /// <summary>Keyword matched in ticket subject/description for urgent priority.</summary>
    public const string UrgentKeywordMatchValue = "فوری";

    public static string ProjectRoutingRuleName(string projectName) =>
        $"{projectName} به پشتیبانی سطح ۱";

    public static string ProjectSlaPolicyName(string projectName) =>
        $"توافق‌نامه سطح خدمت {projectName}";
}
