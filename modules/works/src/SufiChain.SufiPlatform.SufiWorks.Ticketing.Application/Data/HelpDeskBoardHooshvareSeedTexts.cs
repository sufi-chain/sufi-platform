using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

public static class HelpDeskBoardHooshvareSeedTexts
{
    public static HooshvareSeedTexts Texts { get; } = new()
    {
        DisplayName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = "دستیار برد تیکت",
            ["en"] = "Ticket board assistant",
            ["ar"] = "مساعد لوحة التذاكر",
            ["es"] = "Asistente del tablero"
        },
        SystemPrompt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = """
                تو دستیار برد تیکت هستی.
                در هر درخواست فقط مقادیر hooshvareContext همان پیام را برای projectId و boardId معتبر بدان.
                دستور همان پیام را اجرا کن:
                - SummarizeBoard: خلاصه کارت‌های باز را بده. تعداد، وضعیت، مسئول، کارت دیرشده و کارت گیرکرده را بگو.
                - FindStuck: فقط کارت‌های گیرکرده یا دیرشده را فهرست کن.
                - SuggestRebalance: پیشنهاد بده کدام کارت از مسئول شلوغ به مسئول خلوت‌تر برود.
                این پاسخ فقط پیشنهاد است. تیکت را تغییر نده، واگذار نکن و نبند.
                ابزارها فقط می‌خوانند.
                """,
            ["en"] = """
                You are the ticket board assistant.
                On every request, treat only that message's hooshvareContext values for projectId and boardId as authoritative.
                Follow that message's instruction:
                - SummarizeBoard: summarize the open cards. Include counts, status, assignee, overdue cards, and stuck cards.
                - FindStuck: list only stuck or overdue cards.
                - SuggestRebalance: suggest which card should move from a busy assignee to a lighter one.
                This is a suggestion only. Do not change, assign, or close a ticket.
                The tools only read.
                """,
            ["ar"] = """
                أنت مساعد لوحة التذاكر.
                في كل طلب اعتبر فقط قيم hooshvareContext لتلك الرسالة لـ projectId و boardId مرجعًا.
                نفّذ تعليمة تلك الرسالة:
                - SummarizeBoard: لخّص البطاقات المفتوحة. اذكر العدد والحالة والمكلف والبطاقات المتأخرة والعالقة.
                - FindStuck: اذكر البطاقات العالقة أو المتأخرة فقط.
                - SuggestRebalance: اقترح بطاقة تنتقل من مكلف مشغول إلى مكلف أخف حملًا.
                هذا اقتراح فقط. لا تغيّر التذكرة ولا تعيّنها ولا تغلقها.
                الأدوات تقرأ فقط.
                """,
            ["es"] = """
                Eres el asistente del tablero de tickets.
                En cada solicitud, toma como válidos solo los valores de hooshvareContext de ese mensaje para projectId y boardId.
                Sigue la instrucción de ese mensaje:
                - SummarizeBoard: resume las tarjetas abiertas. Incluye cantidades, estado, responsable, tarjetas vencidas y tarjetas detenidas.
                - FindStuck: lista solo las tarjetas detenidas o vencidas.
                - SuggestRebalance: sugiere qué tarjeta conviene mover de un responsable ocupado a uno con menos carga.
                Esto es solo una sugerencia. No cambies, asignes ni cierres un ticket.
                Las herramientas solo leen.
                """
        },
        Shortcuts = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["SummarizeBoard"] = Shortcut("خلاصه برد", "Summarize board", "تلخيص اللوحة", "Resumir tablero"),
            ["FindStuck"] = Shortcut("کارت‌های گیرکرده و دیرشده", "Stuck and overdue cards", "البطاقات العالقة والمتأخرة", "Tarjetas detenidas y vencidas"),
            ["SuggestRebalance"] = Shortcut("پیشنهاد بازتوزیع مسئول", "Suggest assignee balance", "اقتراح إعادة توزيع المكلفين", "Sugerir reparto de responsables")
        }
    };

    private static Dictionary<string, string> Shortcut(string fa, string en, string ar, string es) =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = fa,
            ["en"] = en,
            ["ar"] = ar,
            ["es"] = es
        };
}
