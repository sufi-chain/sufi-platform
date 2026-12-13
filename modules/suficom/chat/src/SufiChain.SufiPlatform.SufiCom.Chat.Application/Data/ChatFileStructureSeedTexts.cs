namespace SufiChain.SufiPlatform.SufiCom.Chat.Data;

public static class ChatFileStructureSeedTexts
{
    public const string ResourceName = "Chat";

    public const string StructureKey = ChatFileStructureKeys.Attachments;

    public static IReadOnlyDictionary<string, string> DisplayName { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "پیوست‌های گفت‌وگو",
        ["en"] = "Chat attachments",
        ["ar"] = "مرفقات الدردشة",
        ["es"] = "Adjuntos de chat"
    };

    public static IReadOnlyDictionary<string, string> Description { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "فایل‌هایی که به پیام‌های گفت‌وگو پیوست می‌شوند و فقط در همان نشست در دسترس‌اند.",
        ["en"] = "Files attached to chat messages, scoped by session.",
        ["ar"] = "الملفات المرفقة برسائل الدردشة، ضمن نطاق الجلسة.",
        ["es"] = "Archivos adjuntos a los mensajes de chat, delimitados por sesión."
    };
}
