namespace SufiChain.SufiPlatform.HelpDesk.Data;

public static class HelpDeskFileStructureSeedTexts
{
    public const string ResourceName = "HelpDesk";

    public const string StructureKey = HelpDeskConsts.AttachmentStructureKey;

    public static IReadOnlyDictionary<string, string> DisplayName { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "پیوست‌های مدیریت خدمات و گردش کار",
        ["en"] = "Service and Workflow Management attachments",
        ["ar"] = "مرفقات إدارة الخدمات وسير العمل",
        ["es"] = "Adjuntos de gestión de servicios y flujo de trabajo"
    };

    public static IReadOnlyDictionary<string, string> Description { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "تصاویر، اسناد و فایل‌های مدیریت خدمات و گردش کار. نظر درخواست پشتیبانی و مقاله پایگاه دانش هر کدام پوشهٔ جدا دارند.",
        ["en"] = "Service and Workflow Management images, documents, and files. Ticket comments and knowledge base articles each have their own folder.",
        ["ar"] = "صور ومستندات وملفات إدارة الخدمات وسير العمل. تعليقات الطلبات ومقالات قاعدة المعرفة لكل منها مجلد خاص.",
        ["es"] = "Imágenes, documentos y archivos de gestión de servicios y flujo de trabajo. Los comentarios de tickets y los artículos de la base de conocimiento tienen cada uno su carpeta."
    };

    public static IReadOnlyDictionary<string, string> TicketStructureDisplayName { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "پیوست‌های خصوصی درخواست پشتیبانی",
        ["en"] = "Private ticket attachments",
        ["ar"] = "مرفقات التذاكر الخاصة",
        ["es"] = "Adjuntos privados de tickets"
    };

    public static IReadOnlyDictionary<string, string> TicketStructureDescription { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "فایل‌های نظر درخواست پشتیبانی. این ساختار عمومی نیست.",
        ["en"] = "Files attached to ticket comments. This structure is not public.",
        ["ar"] = "ملفات مرفقة بتعليقات التذاكر. هذه البنية ليست عامة.",
        ["es"] = "Archivos adjuntos a comentarios de ticket. Esta estructura no es pública."
    };

    public static IReadOnlyDictionary<string, string> TicketCommentFolderName { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "پیوست‌های نظر درخواست پشتیبانی",
        ["en"] = "Ticket comment attachments",
        ["ar"] = "مرفقات تعليقات التذكرة",
        ["es"] = "Adjuntos de comentarios de ticket"
    };

    public static IReadOnlyDictionary<string, string> TicketCommentFolderDescription { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "تصاویر، اسناد و فایل‌هایی که به نظرات درخواست پشتیبانی پیوست می‌شن.",
        ["en"] = "Images, documents, and files attached to ticket comments.",
        ["ar"] = "صور ومستندات وملفات مرفقة بتعليقات التذاكر.",
        ["es"] = "Imágenes, documentos y archivos adjuntos a comentarios de ticket."
    };

    public static IReadOnlyDictionary<string, string> ArticleFolderName { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "پیوست‌های مقاله پایگاه دانش",
        ["en"] = "Knowledge base article attachments",
        ["ar"] = "مرفقات مقالات قاعدة المعرفة",
        ["es"] = "Adjuntos de artículos de la base de conocimiento"
    };

    public static IReadOnlyDictionary<string, string> ArticleFolderDescription { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "تصاویر، اسناد و ویدیوهایی که به مقالات پایگاه دانش پیوست می‌شن.",
        ["en"] = "Public images, documents, and videos attached to knowledge base articles.",
        ["ar"] = "صور ومستندات ومقاطع فيديو عامة مرفقة بمقالات قاعدة المعرفة.",
        ["es"] = "Imágenes, documentos y vídeos públicos adjuntos a artículos de la base de conocimiento."
    };
}
