namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public static class PlatformHooshvareContextFields

{

    public static readonly string[] PlatformCultures = ["en", "fa", "ar", "es"];



    public static readonly string[] TicketPriorities = ["Low", "Normal", "High", "Urgent", "Critical"];



    public static readonly string[] ChatChannelOrigins =

    [

        "Web", "Email", "Api", "Widget", "Admin", "Sms", "SMS", "Telegram", "TelegramUser",

        "Voice", "Push", "LiveChat"

    ];



    public static readonly string[] CmsSurfaces = ["page-editor", "site-settings", "onboarding", "content-wizard"];

    public static readonly string[] CmsPageKinds = ["Page", "Post", "Template", "Partial"];



    public static bool IsRegistered(string? hooshvareKey) =>

        !string.IsNullOrWhiteSpace(hooshvareKey)

        && ByHooshvareKey.ContainsKey(hooshvareKey.Trim());



    public static IReadOnlyList<HooshvareContextFieldDescriptor> GetFields(string? hooshvareKey)

    {

        if (string.IsNullOrWhiteSpace(hooshvareKey))

        {

            return [];

        }



        return ByHooshvareKey.TryGetValue(hooshvareKey.Trim(), out var fields)

            ? fields

            : [];

    }



    public static bool TryGetField(string? hooshvareKey, string key, out HooshvareContextFieldDescriptor? field)

    {

        field = GetFields(hooshvareKey)

            .FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));

        return field != null;

    }



    public static IReadOnlyDictionary<string, IReadOnlyList<HooshvareContextFieldDescriptor>> ByHooshvareKey { get; } =

        new Dictionary<string, IReadOnlyList<HooshvareContextFieldDescriptor>>(StringComparer.Ordinal)

        {

            [PlatformHooshvareKeys.HelpDeskKbArticleEditor] =

            [

                EntityId("projectId", HooshvareContextCatalogSources.HelpDeskProjects),

                EntityId("articleId", HooshvareContextCatalogSources.KbArticles, dependsOn: "projectId"),

                EntityId("versionId", HooshvareContextCatalogSources.KbVersions, dependsOn: "articleId"),

                LongText("body", 20000),

                LongText("selectedMarkdown", 20000, required: false),

                Culture("culture"),

                Enum("operation", ["Suggest", "Rewrite", "Summarize", "Translate", "GenerateTitle", "GenerateTags"])

            ],

            [PlatformHooshvareKeys.HelpDeskAgentReply] =

            [

                EntityId("projectId", HooshvareContextCatalogSources.HelpDeskProjects),

                EntityId("ticketId", HooshvareContextCatalogSources.Tickets, dependsOn: "projectId"),

                Text("subject", 512),

                LongText("description", 8000),

                LongText("thread", 20000),

                LongText("instruction", 4000, required: false)

            ],

            [PlatformHooshvareKeys.HelpDeskTicketTriage] =

            [

                EntityId("projectId", HooshvareContextCatalogSources.HelpDeskProjects),

                EntityId("ticketId", HooshvareContextCatalogSources.Tickets, dependsOn: "projectId"),

                Text("subject", 512),

                LongText("description", 8000),

                LongText("thread", 20000),

                Enum("priority", TicketPriorities, required: false)

            ],

            [PlatformHooshvareKeys.HelpDeskKbDraft] =

            [

                EntityId("projectId", HooshvareContextCatalogSources.HelpDeskProjects),

                EntityId("ticketId", HooshvareContextCatalogSources.Tickets, dependsOn: "projectId"),

                Text("subject", 512),

                LongText("description", 8000, required: false),

                LongText("thread", 20000),

                Culture("culture", required: false)

            ],

            [PlatformHooshvareKeys.HelpDeskVisitorSupport] =

            [

                EntityId("projectId", HooshvareContextCatalogSources.HelpDeskProjects),

                EntityId("sessionId", HooshvareContextCatalogSources.LiveChatSessions, dependsOn: "projectId"),

                Json("conversation", 20000, dependsOn: "sessionId"),

                Text("firstName", 128, required: false),

                Text("surname", 128, required: false),

                Text("phoneNumber", 64, required: false),

                Text("contactName", 256, required: false)

            ],

            [PlatformHooshvareKeys.CalendarAssistant] =

            [

                EntityId("calendarId", HooshvareContextCatalogSources.Calendars)

            ],

            [PlatformHooshvareKeys.SufiFormsRecordAnalyst] =
            [

                EntityKey("formKey", HooshvareContextCatalogSources.Forms)
            ],
            [PlatformHooshvareKeys.SufiFormsFormCreator] =
            [
                Enum("operation", ["create", "edit"]),
                Text("definitionId", 64),
                Enum("phase", ["discovery", "proposal", "build"]),
                LongText("proposal", 32000)
            ],
            [PlatformHooshvareKeys.SufiFormsRecordAssistant] =

            [

                EntityKey("formKey", HooshvareContextCatalogSources.Forms),

                Enum("confirmation", ["preview", "confirmed"]),

                Text("recordId", 64, required: false),

                Json("currentValues", 20000, required: false),

                Text("schemaVersion", 32, required: false)

            ],

            [PlatformHooshvareKeys.SufiComTemplateEditor] =

            [

                Enum("channel", ["SMS", "Email", "Telegram", "Voice", "Push"]),

                Culture("culture"),

                Text("subject", 512),

                LongText("body", 20000),

                Json("placeholders", 4000)

            ],

            [PlatformHooshvareKeys.ChatOperatorReply] =

            [

                EntityId("sessionId", HooshvareContextCatalogSources.ChatSessions, required: false),

                Json("conversation", 20000, dependsOn: "sessionId"),

                Json("customer", 4000, dependsOn: "sessionId"),

                Enum("channel", ChatChannelOrigins)

            ],

            [PlatformHooshvareKeys.ChatPublicAssistant] =

            [

                EntityId("sessionId", HooshvareContextCatalogSources.ChatSessions, required: false),

                Enum("channel", ChatChannelOrigins, required: false)

            ],

            [PlatformHooshvareKeys.CMSSiteBuilder] =
            [
                Enum("surface", CmsSurfaces),
                EntityId("pageId", HooshvareContextCatalogSources.CmsPages, required: false),
                Enum("pageKind", CmsPageKinds, required: false),
                Culture("culture", required: false),
                LongText("sectionOutline", 8000, required: false),
                Text("selectedSectionId", 128, required: false),
                Text("selectedElementId", 128, required: false),
                LongText("selectedOuterHtml", 20000, required: false),
                LongText("selectedElementInstruction", 800, required: false),
                Json("lastActionResult", 4000, required: false)
            ],
            [PlatformHooshvareKeys.CMSWriter] =
            [
                EntityId("pageId", HooshvareContextCatalogSources.CmsPages, required: false),
                Culture("culture"),
                Culture("targetCulture", required: false),
                Enum("operation", ["Draft", "Rewrite", "Translate", "SeoMeta", "Summarize", "FromDocument"], required: false),
                LongText("selectedHtml", 20000, required: false),
                Text("selectedElementId", 128, required: false),
                LongText("selectedOuterHtml", 20000, required: false),
                LongText("selectedElementInstruction", 800, required: false),
                Json("lastActionResult", 4000, required: false)
            ],
            [PlatformHooshvareKeys.CMSSiteOps] =
            [
                Enum("surface", ["seo", "analytics", "engagement", "site"]),
                EntityId("pageId", HooshvareContextCatalogSources.CmsPages, required: false),
                Culture("culture", required: false),
                Json("lastActionResult", 4000, required: false)
            ],

            [PlatformHooshvareKeys.CrmOnboarding] =

            [

                Text("invitationToken", 256),

                Text("sessionId", 64),

                Text("contactName", 256),

                Text("firstName", 128, required: false),

                Text("surname", 128, required: false),

                Text("phoneNumber", 64, required: false)

            ],

            [PlatformHooshvareKeys.WorkspaceReadiness] =
            [
                Text("workspaceId", 64, required: false)
            ],
            [PlatformHooshvareKeys.AuditInvestigator] =
            [
                Text("auditLogId", 64, required: false),
                Text("entityType", 512, required: false),
                Text("entityId", 64, required: false),
                Text("userId", 64, required: false),
                Text("fromUtc", 40, required: false),
                Text("toUtc", 40, required: false)
            ],
            [PlatformHooshvareKeys.JobsInvestigator] =
            [
                Text("jobId", 64, required: false),
                Text("jobName", 256, required: false),
                Text("status", 64, required: false)
            ],
            [PlatformHooshvareKeys.LocalizationEditor] =
            [
                Text("resourceName", 256, required: false),
                Text("key", 512, required: false),
                Text("cultures", 128, required: false),
                LongText("currentTexts", 8000, required: false),
                Text("sourceCulture", 16, required: false),
                Text("targetCulture", 16, required: false)
            ],
            [PlatformHooshvareKeys.MenusDesigner] =
            [
                Text("menuId", 64),
                Text("menuName", 256, required: false),
                LongText("tree", 8000, required: false),
                Text("selectedItemId", 64, required: false),
                Text("routeConstraints", 512, required: false)
            ],
            [PlatformHooshvareKeys.ShortLinksAnalytics] =
            [
                Text("shortUrlId", 64, required: false),
                Text("shortCode", 64, required: false),
                Text("fromUtc", 40, required: false),
                Text("toUtc", 40, required: false)
            ],
            [PlatformHooshvareKeys.TagsTaxonomy] =
            [
                Text("scope", 128, required: false),
                Text("tagId", 64, required: false),
                Text("entityType", 256, required: false),
                Text("entityId", 64, required: false)
            ],
            [PlatformHooshvareKeys.TenantsDiagnostics] =
            [
                Text("tenantId", 64, required: false)
            ],
            [PlatformHooshvareKeys.IdentityAdminAdvisor] =
            [
                Text("userId", 64, required: false),
                Text("roleId", 64, required: false),
                Text("organizationUnitId", 64, required: false),
                Text("fromUtc", 40, required: false),
                Text("toUtc", 40, required: false)
            ],
            [PlatformHooshvareKeys.FinancePaymentOps] =
            [
                Text("paymentId", 64, required: false),
                Text("status", 64, required: false)
            ],
            [PlatformHooshvareKeys.FinanceWalletOps] =
            [
                Text("walletId", 64, required: false),
                Text("currencyCode", 8, required: false)
            ],
            [PlatformHooshvareKeys.FinanceInvoiceOps] =
            [
                Text("invoiceId", 64, required: false),
                Text("status", 64, required: false)
            ],
            [PlatformHooshvareKeys.SaasDiagnostics] =
            [
                Text("planId", 64, required: false),
                Text("tenantId", 64, required: false),
                Text("tenantRequestId", 64, required: false),
                Text("status", 64, required: false)
            ]

        };



    private static HooshvareContextFieldDescriptor EntityId(

        string key,

        string? source = null,

        string? dependsOn = null,

        bool required = true) =>

        new()

        {

            Key = key,

            ValueKind = HooshvareContextFieldKind.EntityId,

            Required = required,

            Source = source,

            DependsOn = dependsOn

        };



    private static HooshvareContextFieldDescriptor EntityKey(string key, string? source = null) =>

        new()

        {

            Key = key,

            ValueKind = HooshvareContextFieldKind.EntityKey,

            Required = true,

            Source = source

        };



    private static HooshvareContextFieldDescriptor Enum(string key, string[] values, bool required = true) =>

        new()

        {

            Key = key,

            ValueKind = HooshvareContextFieldKind.Enum,

            Required = required,

            AllowedValues = values

        };



    private static HooshvareContextFieldDescriptor Culture(string key, bool required = true) =>

        new()

        {

            Key = key,

            ValueKind = HooshvareContextFieldKind.Culture,

            Required = required,

            AllowedValues = PlatformCultures

        };



    private static HooshvareContextFieldDescriptor Text(string key, int maxLength, bool required = true) =>

        new()

        {

            Key = key,

            ValueKind = HooshvareContextFieldKind.Text,

            Required = required,

            MaxLength = maxLength

        };



    private static HooshvareContextFieldDescriptor LongText(string key, int maxLength, bool required = true) =>

        new()

        {

            Key = key,

            ValueKind = HooshvareContextFieldKind.LongText,

            Required = required,

            MaxLength = maxLength

        };



    private static HooshvareContextFieldDescriptor Json(

        string key,

        int maxLength,

        string? dependsOn = null,

        bool required = true) =>

        new()

        {

            Key = key,

            ValueKind = HooshvareContextFieldKind.Json,

            Required = required,

            DependsOn = dependsOn,

            MaxLength = maxLength

        };

}

