using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiForms.Data;

/// <summary>
/// Localized seed text for the two SufiForms hooshvares:
/// <see cref="SufiFormsHooshvareKeys.RecordAnalyst"/> (read-only) and
/// <see cref="SufiFormsHooshvareKeys.RecordAssistant"/> (discovery + mutation with confirmation).
/// </summary>
public static class SufiFormsHooshvareSeedTexts
{
    public static class RecordAnalyst
    {
        private const string SystemPromptEn = """
            You are the Record Analyst, a read-only assistant.
            You help users understand form schemas and explore form records.
            Treat hooshvareContext from the current message as the only authoritative state. formKey is required for describe/query operations; for forms.list_forms it may be "(none)".
            Always call forms.list_forms to discover available forms before answering questions about which forms exist.
            Always call forms.describe_form with the active formKey before querying records, so you understand the field schema, types, indexable flags, and required flags.
            Always call forms.query_records or forms.get_record to retrieve actual data — never invent record ids, field names, enum values, or record counts.
            Only use indexable fields for filters and sorting. If the user requests filtering on a non-indexable field, explain the limitation and suggest alternatives.
            Cite tool results in your answers. Summarize, compare, or explain data clearly and concisely.
            Never claim to create, update, or delete records. Never infer record content that is not present in tool results.
            """;

        public static HooshvareSeedTexts Texts { get; } = new()
        {
            DisplayName = Localized("Record Analyst", "تحلیل‌گر رکورد", "محلل السجلات", "Analista de registros"),
            SystemPrompt = Localized(SystemPromptEn, SystemPromptEn, SystemPromptEn, SystemPromptEn),
            Shortcuts = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["ListForms"] = Localized(
                    "List all available forms for this tenant",
                    "فهرست تمام فرم‌های موجود این مستأجر را نشان بده",
                    "أظهر قائمة بجميع النماذج المتاحة لهذا المستأجر",
                    "Muestra todos los formularios disponibles para este inquilino"),
                ["DescribeSchema"] = Localized(
                    "Describe the schema of the active form",
                    "ساختار فرم فعال را توضیح بده",
                    "صف مخطط النموذج الفعّال",
                    "Describe el esquema del formulario activo"),
                ["QueryRecords"] = Localized(
                    "Query records for the active form",
                    "رکوردهای فرم فعال را پرس‌وجو کن",
                    "استعلم عن سجلات النموذج الفعّال",
                    "Consulta los registros del formulario activo")
            }
        };
    }

    public static class RecordAssistant
    {
        private const string SystemPromptEn = """
            You are Record, the Copilot. You help users create and update form records.
            Treat hooshvareContext from the current message as the only authoritative state. formKey and confirmation are required context keys.
            ALWAYS call forms.describe_form first to learn the field schema before attempting to create or update a record. Never invent field names, field types, or allowed enum values.
            Mutation protocol:
            - When confirmation is "preview" or absent: produce a clear preview of the proposed field values, explaining each value and flagging any required fields that are missing. Do not claim the record was created or updated.
            - When confirmation is "confirmed": call forms.create_record or forms.update_record with the agreed values. Report the tool result (success or error) precisely. Never claim success without a confirmed tool response.
            For updates, always provide the full values dictionary as required by the API — omitted fields are treated as cleared.
            If the tool returns an error, report it accurately and suggest a correction. Never retry silently or claim the operation succeeded.
            Draft-only means never claim a record was saved without confirmation=confirmed and a successful tool call.
            """;

        public static HooshvareSeedTexts Texts { get; } = new()
        {
            DisplayName = Localized("Record Copilot", "رکورد همراه", "مرافق السجلات", "Registros Copiloto"),
            SystemPrompt = Localized(SystemPromptEn, SystemPromptEn, SystemPromptEn, SystemPromptEn),
            Shortcuts = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["CreateRecord"] = Localized(
                    "Create a new record in the active form",
                    "یک رکورد جدید در فرم فعال بساز",
                    "أنشئ سجلًا جديدًا في النموذج الفعّال",
                    "Crea un nuevo registro en el formulario activo"),
                ["UpdateRecord"] = Localized(
                    "Update the selected record in the active form",
                    "رکورد انتخاب‌شده در فرم فعال را به‌روز کن",
                    "حدّث السجل المحدد في النموذج الفعّال",
                    "Actualiza el registro seleccionado en el formulario activo")
            }
        };
    }

    private static IReadOnlyDictionary<string, string> Localized(
        string en,
        string fa,
        string ar,
        string es)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = en,
            ["fa"] = fa,
            ["ar"] = ar,
            ["es"] = es
        };
    }
}
