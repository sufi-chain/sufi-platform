namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Data;

public static class HelpDeskKbGuidanceMcpToolSeedTexts
{
    public const string SearchProjectGuidance = "helpdesk.kb.search_project_guidance";
    public const string GetArticleEvidence = "helpdesk.kb.get_article_evidence";

    public static IReadOnlyList<string> ToolNames { get; } = [SearchProjectGuidance, GetArticleEvidence];

    public static IReadOnlyDictionary<string, string> EvidenceDisplayNames { get; } =
        new Dictionary<string, string>
        {
            ["en"] = "Read article evidence",
            ["fa"] = "خواندن شواهد مقاله",
            ["ar"] = "قراءة أدلة المقالة",
            ["es"] = "Leer evidencia del artículo"
        };

    public static IReadOnlyDictionary<string, string> EvidenceDescriptions { get; } =
        new Dictionary<string, string>
        {
            ["en"] = "Reads a limited passage from a cited article version after checking current access. Only snapshots matching currently published public content are available.",
            ["fa"] = "پس از بررسی دسترسی فعلی، بخشی محدود از نسخه ارجاع‌شده مقاله را می‌خواند. فقط نسخه‌های مطابق با محتوای عمومی و منتشرشده فعلی در دسترس هستند.",
            ["ar"] = "يقرأ مقطعًا محدودًا من نسخة المقالة المشار إليها بعد التحقق من الوصول الحالي. تتاح فقط النسخ المطابقة للمحتوى العام المنشور حاليًا.",
            ["es"] = "Lee un pasaje limitado de la versión citada tras comprobar el acceso actual. Solo están disponibles las versiones que coinciden con el contenido público publicado actualmente."
        };

    public static IReadOnlyDictionary<string, string> DisplayNames { get; } =
        new Dictionary<string, string>
        {
            ["en"] = "Search help articles",
            ["fa"] = "جستجو در مقاله‌های راهنما",
            ["ar"] = "البحث في مقالات المساعدة",
            ["es"] = "Buscar artículos de ayuda"
        };

    public static IReadOnlyDictionary<string, string> Descriptions { get; } =
        new Dictionary<string, string>
        {
            ["en"] = "Searches published guidance in one explicitly selected active HelpDesk Knowledge Base project and returns complete articles with citations.",
            ["fa"] = "راهنمای منتشرشده را فقط در یک پروژه فعال و مشخص پایگاه دانش جستجو می‌کند و متن کامل همراه ارجاع برمی‌گرداند.",
            ["ar"] = "يبحث في الإرشادات المنشورة ضمن مشروع نشط ومحدد في قاعدة المعرفة ويعيد المقالات كاملة مع المراجع.",
            ["es"] = "Busca orientación publicada en un único proyecto activo y explícito de la base de conocimiento y devuelve artículos completos con citas."
        };
}
