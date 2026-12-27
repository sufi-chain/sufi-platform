using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

/// <summary>
/// Culture-specific inbox category display names for ticket event categories,
/// seeded into the SufiCom resource as <c>InboxCategory:{event}:DisplayName</c>.
/// </summary>
public static class TicketingInboxCategorySeedTexts
{
    public const string SufiComResourceName = "SufiCom";

    public static IReadOnlyList<string> Categories { get; } =
        Enum.GetNames<TicketEventType>();

    public static IReadOnlyDictionary<string, string> GetDisplayNames(string categorySlug) =>
        categorySlug switch
        {
            nameof(TicketEventType.Created) => Cultures(
                fa: "ایجاد شد",
                en: "Created",
                ar: "تم الإنشاء",
                es: "Creado"),
            nameof(TicketEventType.PriorityChanged) => Cultures(
                fa: "تغییر اولویت",
                en: "Priority changed",
                ar: "تغيرت الأولوية",
                es: "Prioridad cambiada"),
            nameof(TicketEventType.Routed) => Cultures(
                fa: "مسیریابی شد",
                en: "Routed",
                ar: "تم التوجيه",
                es: "Enrutado"),
            nameof(TicketEventType.Assigned) => Cultures(
                fa: "محول شد",
                en: "Assigned",
                ar: "تم الإسناد",
                es: "Asignado"),
            nameof(TicketEventType.Reassigned) => Cultures(
                fa: "محول مجدد شد",
                en: "Reassigned",
                ar: "أُعيد الإسناد",
                es: "Reasignado"),
            nameof(TicketEventType.Replied) => Cultures(
                fa: "پاسخ داده شد",
                en: "Replied",
                ar: "تم الرد",
                es: "Respondido"),
            nameof(TicketEventType.NoteAdded) => Cultures(
                fa: "یادداشت داخلی افزوده شد",
                en: "Internal note added",
                ar: "تمت إضافة ملاحظة داخلية",
                es: "Nota interna añadida"),
            nameof(TicketEventType.StatusChanged) => Cultures(
                fa: "تغییر وضعیت",
                en: "Status changed",
                ar: "تغيرت الحالة",
                es: "Estado cambiado"),
            nameof(TicketEventType.SlaAtRisk) => Cultures(
                fa: "SLA در معرض ریسک",
                en: "SLA at risk",
                ar: "SLA في خطر",
                es: "SLA en riesgo"),
            nameof(TicketEventType.SlaBreached) => Cultures(
                fa: "SLA نقض شد",
                en: "SLA breached",
                ar: "تم خرق اتفاقية مستوى الخدمة",
                es: "SLA incumplido"),
            nameof(TicketEventType.Escalated) => Cultures(
                fa: "تشدید شد",
                en: "Escalated",
                ar: "تم التصعيد",
                es: "Escalado"),
            nameof(TicketEventType.ReferredToOu) => Cultures(
                fa: "ارجاع به تیم",
                en: "Referred to team",
                ar: "أُحيل إلى الفريق",
                es: "Referido al equipo"),
            nameof(TicketEventType.Resolved) => Cultures(
                fa: "حل شد",
                en: "Resolved",
                ar: "تم الحل",
                es: "Resuelto"),
            nameof(TicketEventType.Closed) => Cultures(
                fa: "بسته شد",
                en: "Closed",
                ar: "تم الإغلاق",
                es: "Cerrado"),
            nameof(TicketEventType.Reopened) => Cultures(
                fa: "باز مجدد شد",
                en: "Reopened",
                ar: "أُعيد فتحه",
                es: "Reabierto"),
            nameof(TicketEventType.Cancelled) => Cultures(
                fa: "لغو شد",
                en: "Cancelled",
                ar: "أُلغي",
                es: "Cancelado"),
            nameof(TicketEventType.KbDraftCreated) => Cultures(
                fa: "پیش‌نویس پایگاه دانش ایجاد شد",
                en: "Knowledge base draft created",
                ar: "تم إنشاء مسودة قاعدة المعرفة",
                es: "Borrador de base de conocimiento creado"),
            nameof(TicketEventType.InvoicePaid) => Cultures(
                fa: "فاکتور پرداخت شد",
                en: "Invoice paid",
                ar: "تم دفع الفاتورة",
                es: "Factura pagada"),
            nameof(TicketEventType.InvoiceRefunded) => Cultures(
                fa: "فاکتور بازپرداخت شد",
                en: "Invoice refunded",
                ar: "تم استرداد الفاتورة",
                es: "Factura reembolsada"),
            nameof(TicketEventType.IssueLinked) => Cultures(
                fa: "پیوند افزوده شد",
                en: "Issue linked",
                ar: "تم ربط المشكلة",
                es: "Problema vinculado"),
            nameof(TicketEventType.IssueUnlinked) => Cultures(
                fa: "پیوند برداشته شد",
                en: "Issue unlinked",
                ar: "أُزيل رابط المشكلة",
                es: "Vínculo quitado"),
            _ => throw new KeyNotFoundException($"Missing ticketing inbox category seed texts for '{categorySlug}'.")
        };

    private static IReadOnlyDictionary<string, string> Cultures(string fa, string en, string ar, string es) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = fa,
            ["en"] = en,
            ["ar"] = ar,
            ["es"] = es
        };
}
