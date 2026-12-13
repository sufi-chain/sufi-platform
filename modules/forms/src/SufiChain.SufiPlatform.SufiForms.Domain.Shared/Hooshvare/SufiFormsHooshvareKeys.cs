namespace SufiChain.SufiPlatform.SufiForms;

/// <summary>
/// Stable platform hooshvare keys owned by the SufiForms module.
/// Values mirror <c>PlatformHooshvareKeys</c> in the AI.Hooshvare module and are used for
/// seed/localization/settings defaults. Keep values in sync with
/// <c>SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.PlatformHooshvareKeys</c>.
/// </summary>
public static class SufiFormsHooshvareKeys
{
    public const string LocalizationResourceName = "SufiForms";
    public const int EntityVersion = 2;

    public const string RecordAnalyst = "SufiForms:RecordAnalyst";
    public const string RecordAssistant = "SufiForms:RecordAssistant";
    public const string FormCreator = "SufiForms:FormCreator";

    public static class Tools
    {
        public const string DesignerCatalog = "forms.get_designer_catalog";
        public const string GetDefinition = "forms.get_definition";
        public const string CreateDefinition = "forms.create_definition";
        public const string UpdateDefinition = "forms.update_definition";
        public const string ListForms = "forms.list_forms";
        public const string DescribeForm = "forms.describe_form";
        public const string QueryRecords = "forms.query_records";
        public const string GetRecord = "forms.get_record";
        public const string CreateRecord = "forms.create_record";
        public const string UpdateRecord = "forms.update_record";
        public const string AskUser = "forms.ask_user";
        public const string FillField = "forms.fill_field";
        public const string GetFillState = "forms.get_fill_state";
        public const string SubmitForm = "forms.submit_form";
    }

    public static class Context
    {
        public const string FormKey = "formKey";
        public const string RecordId = "recordId";
        public const string CurrentValues = "currentValues";
        public const string SchemaVersion = "schemaVersion";

        /// <summary>Confirmation state for Assistant mutations: "preview" | "confirmed".</summary>
        public const string Confirmation = "confirmation";
    }

    public static class Shortcuts
    {
        public static class RecordAnalyst
        {
            public const string ListForms = "ListForms";
            public const string DescribeSchema = "DescribeSchema";
            public const string QueryRecords = "QueryRecords";
        }

        public static class RecordAssistant
        {
            public const string CreateRecord = "CreateRecord";
            public const string UpdateRecord = "UpdateRecord";
        }
    }
}
