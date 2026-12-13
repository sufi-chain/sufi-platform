namespace SufiChain.SufiPlatform.SufiForms.Data;

/// <summary>
/// Culture-specific MCP tool labels for SufiForms tools.
/// </summary>
public static class FormsMcpToolSeedTexts
{
    public static IReadOnlyList<string> ToolNames { get; } =
    [
        SufiFormsHooshvareKeys.Tools.DesignerCatalog,
        SufiFormsHooshvareKeys.Tools.GetDefinition,
        SufiFormsHooshvareKeys.Tools.CreateDefinition,
        SufiFormsHooshvareKeys.Tools.UpdateDefinition,
        SufiFormsHooshvareKeys.Tools.ListForms,
        SufiFormsHooshvareKeys.Tools.DescribeForm,
        SufiFormsHooshvareKeys.Tools.QueryRecords,
        SufiFormsHooshvareKeys.Tools.GetRecord,
        SufiFormsHooshvareKeys.Tools.CreateRecord,
        SufiFormsHooshvareKeys.Tools.UpdateRecord
    ];

    private static readonly Dictionary<string, FormsMcpToolSeedTextSet> Texts =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [SufiFormsHooshvareKeys.Tools.DesignerCatalog] = new(
                DisplayNames: Cultures(fa: "فهرست قابلیت‌های فرم", en: "Form designer catalog", ar: "كتالوج مصمم النماذج", es: "Catálogo del diseñador"),
                Descriptions: Cultures(fa: "نوع فیلدها، قابلیت ایندکس و تنظیمات را نشان می‌دهد. پیش از طراحی بخوانید.", en: "Returns supported field types, indexing flags and field options. Read before proposing or building a form.", ar: "يعيد أنواع الحقول والفهرسة والخيارات. اقرأه قبل تصميم النموذج.", es: "Devuelve tipos de campos, índices y opciones. Consúltalo antes de diseñar.")),
            [SufiFormsHooshvareKeys.Tools.GetDefinition] = new(
                DisplayNames: Cultures(fa: "مشاهده تعریف فرم", en: "Open form definition", ar: "فتح تعريف النموذج", es: "Abrir definición"),
                Descriptions: Cultures(fa: "تعریف کامل فرم و شناسه فیلدها را برمی‌گرداند. پیش از ویرایش بخوانید.", en: "Returns the complete current definition and field IDs, including drafts. Read before editing.", ar: "يعيد التعريف الحالي ومعرفات الحقول بما فيها المسودات. اقرأه قبل التعديل.", es: "Devuelve la definición actual y los identificadores de campos, incluidos borradores. Consúltala antes de editar.")),
            [SufiFormsHooshvareKeys.Tools.CreateDefinition] = new(
                DisplayNames: Cultures(fa: "ساخت پیش‌نویس فرم", en: "Build draft form", ar: "إنشاء مسودة نموذج", es: "Crear borrador"),
                Descriptions: Cultures(fa: "ساختار پیش‌نویس را در ساخت تأییدشده آماده می‌کند. برنامه پس از موفقیت آن را ذخیره می‌کند.", en: "Stages one complete draft schema inside a confirmed Form Creator build. The application saves it after the turn succeeds.", ar: "يجهّز مخطط مسودة ضمن إنشاء مؤكّد. يحفظه التطبيق بعد نجاح العملية.", es: "Prepara un esquema completo tras la confirmación. La aplicación lo guarda al completar la operación.")),
            [SufiFormsHooshvareKeys.Tools.UpdateDefinition] = new(
                DisplayNames: Cultures(fa: "ویرایش پیش‌نویس فرم", en: "Update draft form", ar: "تحديث مسودة النموذج", es: "Actualizar borrador"),
                Descriptions: Cultures(fa: "ویرایش پیش‌نویس تأییدشده را آماده می‌کند. همه فیلدها و شناسه‌ها را حفظ کنید. فرم منتشرشده قابل ویرایش نیست.", en: "Stages an edit to the exact confirmed draft. Send all fields and preserve existing IDs. Published forms cannot be edited here.", ar: "يجهّز تعديل المسودة المؤكدة. أرسل جميع الحقول مع معرفاتها. لا يمكن تعديل النماذج المنشورة هنا.", es: "Prepara la edición del borrador confirmado. Envía todos los campos conservando sus identificadores. No admite formularios publicados.")),
            [SufiFormsHooshvareKeys.Tools.ListForms] = new(
                DisplayNames: Cultures(
                    fa: "فهرست فرم‌ها",
                    en: "List forms",
                    ar: "قائمة النماذج",
                    es: "Listar formularios"),
                Descriptions: Cultures(
                    fa: "فرم‌های منتشرشده و فعال این محیط را نشان می‌دهد. قبل از پرس‌وجو از رکوردها از این ابزار استفاده کنید.",
                    en: "Shows the published, active forms in this workspace. Use this before asking about records.",
                    ar: "يعرض النماذج المنشورة والنشطة في هذه البيئة. استخدمه قبل الاستعلام عن السجلات.",
                    es: "Muestra los formularios publicados y activos de este espacio. Úselo antes de consultar registros.")),

            [SufiFormsHooshvareKeys.Tools.DescribeForm] = new(
                DisplayNames: Cultures(
                    fa: "شرح فرم",
                    en: "Describe form",
                    ar: "وصف النموذج",
                    es: "Describir formulario"),
                Descriptions: Cultures(
                    fa: "ساختار فیلدهای یک فرم منتشرشده را برمی‌گرداند؛ از جمله نوع، الزامی بودن و قابل‌فیلتر بودن.",
                    en: "Returns the published form’s field schema, including types, required flags, and which fields can be filtered.",
                    ar: "يعيد مخطط حقول النموذج المنشور بما في ذلك الأنواع والحقول المطلوبة والقابلة للتصفية.",
                    es: "Devuelve el esquema de campos del formulario publicado, con tipos, obligatorios y campos filtrables.")),

            [SufiFormsHooshvareKeys.Tools.QueryRecords] = new(
                DisplayNames: Cultures(
                    fa: "جستجوی رکوردها",
                    en: "Search records",
                    ar: "البحث في السجلات",
                    es: "Buscar registros"),
                Descriptions: Cultures(
                    fa: "رکوردهای فرم را با فیلتر روی فیلدهای قابل‌ایندکس جستجو می‌کند.",
                    en: "Searches form records. Filters and sorting only work on indexable fields.",
                    ar: "يبحث في سجلات النموذج. التصفية والترتيب يعملان فقط على الحقول القابلة للفهرسة.",
                    es: "Busca registros del formulario. Filtros y ordenación solo en campos indexables.")),

            [SufiFormsHooshvareKeys.Tools.GetRecord] = new(
                DisplayNames: Cultures(
                    fa: "مشاهده رکورد",
                    en: "Open record",
                    ar: "فتح سجل",
                    es: "Abrir registro"),
                Descriptions: Cultures(
                    fa: "یک رکورد فرم را با همه مقادیر فیلد برمی‌گرداند.",
                    en: "Returns one form record, including all field values.",
                    ar: "يعيد سجلاً واحداً مع جميع قيم الحقول.",
                    es: "Devuelve un registro con todos los valores de campo.")),

            [SufiFormsHooshvareKeys.Tools.CreateRecord] = new(
                DisplayNames: Cultures(
                    fa: "ایجاد رکورد",
                    en: "Create record",
                    ar: "إنشاء سجل",
                    es: "Crear registro"),
                Descriptions: Cultures(
                    fa: "رکورد جدیدی مطابق طرح فرم ایجاد می‌کند. ابتدا ساختار فرم را بخوانید.",
                    en: "Creates a new record that matches the published form schema. Describe the form first.",
                    ar: "ينشئ سجلاً جديداً وفق مخطط النموذج المنشور. اقرأ مخطط النموذج أولاً.",
                    es: "Crea un registro nuevo según el esquema publicado. Describa el formulario primero.")),

            [SufiFormsHooshvareKeys.Tools.UpdateRecord] = new(
                DisplayNames: Cultures(
                    fa: "به‌روزرسانی رکورد",
                    en: "Update record",
                    ar: "تحديث سجل",
                    es: "Actualizar registro"),
                Descriptions: Cultures(
                    fa: "مقادیر یک رکورد موجود را به‌روز می‌کند. فیلدهای جاافتاده پاک می‌شوند.",
                    en: "Updates an existing record. Omitted fields are treated as cleared.",
                    ar: "يحدّث سجلاً موجوداً. الحقول المحذوفة تُعدّ فارغة.",
                    es: "Actualiza un registro existente. Los campos omitidos se consideran vacíos."))
        };

    public static FormsMcpToolSeedTextSet Get(string toolName)
    {
        return Texts.TryGetValue(toolName, out var textSet)
            ? textSet
            : throw new KeyNotFoundException($"Missing MCP seed texts for tool '{toolName}'.");
    }

    private static IReadOnlyDictionary<string, string> Cultures(string fa, string en, string ar, string es) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = fa,
            ["en"] = en,
            ["ar"] = ar,
            ["es"] = es
        };
}

public sealed record FormsMcpToolSeedTextSet(
    IReadOnlyDictionary<string, string> DisplayNames,
    IReadOnlyDictionary<string, string> Descriptions);
