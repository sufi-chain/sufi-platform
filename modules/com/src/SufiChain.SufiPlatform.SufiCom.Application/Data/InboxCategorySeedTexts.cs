using SufiChain.SufiPlatform.SufiCom.Notifications;

namespace SufiChain.SufiPlatform.SufiCom.Data;

/// <summary>
/// Culture-specific inbox category display names seeded into business localization.
/// </summary>
public static class InboxCategorySeedTexts
{
    public const string System = NotificationCategories.System;
    public const string Security = NotificationCategories.Security;
    public const string Workflow = NotificationCategories.Workflow;

    public static IReadOnlyList<string> StandardCategories { get; } = [System, Security, Workflow];

    public static IReadOnlyDictionary<string, string> GetDisplayNames(string categorySlug) =>
        categorySlug switch
        {
            System => Cultures(
                fa: "سیستم",
                en: "System",
                ar: "النظام",
                es: "Sistema"),
            Security => Cultures(
                fa: "امنیت",
                en: "Security",
                ar: "الأمان",
                es: "Seguridad"),
            Workflow => Cultures(
                fa: "گردش کار",
                en: "Workflow",
                ar: "سير العمل",
                es: "Flujo de trabajo"),
            _ => throw new KeyNotFoundException($"Missing inbox category seed texts for '{categorySlug}'.")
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
