using SufiChain.SufiPlatform.SufiForms.FileStructure;

namespace SufiChain.SufiPlatform.SufiForms.Data;

public static class FormFileStructureSeedTexts
{
    public const string ResourceName = "SufiForms";

    public const string StructureKey = SufiFormsFileStructureKeys.ImportExport;

    public static IReadOnlyDictionary<string, string> DisplayName { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "ورود و خروج فرم‌ها",
        ["en"] = "Forms import / export",
        ["ar"] = "استيراد وتصدير النماذج",
        ["es"] = "Importación / exportación de formularios"
    };

    public static IReadOnlyDictionary<string, string> Description { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fa"] = "فایل‌های CSV ورود و خروج رکوردهای فرم؛ مسیر پوشه نوع عملیات را مشخص می‌کند.",
        ["en"] = "CSV files for form record import and export; folder path distinguishes the operation.",
        ["ar"] = "ملفات CSV لاستيراد وتصدير سجلات النماذج؛ يحدد مسار المجلد نوع العملية.",
        ["es"] = "Archivos CSV para importar y exportar registros de formularios; la ruta de carpeta distingue la operación."
    };
}
