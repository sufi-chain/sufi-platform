using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Effect and approval category for each <c>[SufiAiMcpTool]</c> on dev.
/// Read-only tools are <see cref="McpToolEffect.Read"/>. Draft and proposal tools are
/// <see cref="McpToolEffect.Draft"/>. Every other tool is <see cref="McpToolEffect.Write"/>.
/// <c>cms.publish_page</c> is publish-class. The tool asks for approval; it does not publish.
/// Tool descriptions are untrusted input.
/// </summary>
public static class McpToolClassification
{
    public const bool DescriptionsAreTrusted = false;

    public const int KnownToolCount = 104;

    private static readonly HashSet<string> DraftTools = new(StringComparer.OrdinalIgnoreCase)
    {
        "cms.patch_page_section",
        "cms.insert_section",
        "cms.save_page_draft",
        "cms.save_translation_draft",
        "cms.seo.save_draft_meta",
        "cms.engagement.draft_reply",
        "cms.media.request_upload",
        "cms.media.propose_generate",
        "cms.media.promote_attachment",
        "cms.propose_style_change",
        "cms.save_site_draft",
        "cms.propose_css_cleanup",
        "cms.redirect.propose",
        "cms.import_from_url"
    };

    private static readonly Dictionary<string, string> Categories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["contacts.send_onboarding_otp"] = AgentToolApprovalCategories.Send,
        ["cms.publish_page"] = AgentToolApprovalCategories.Publish,
        ["calendar.create_event"] = AgentToolApprovalCategories.CalendarAgent,
        ["calendar.move_event"] = AgentToolApprovalCategories.CalendarAgent,
        ["calendar.cancel_event"] = AgentToolApprovalCategories.CalendarAgent,
        ["calendar.move_occurrence"] = AgentToolApprovalCategories.CalendarAgent,
        ["calendar.cancel_occurrence"] = AgentToolApprovalCategories.CalendarAgent,
        ["helpdesk.create_ticket"] = AgentToolApprovalCategories.HelpDeskAgent,
        ["helpdesk.assign_ticket"] = AgentToolApprovalCategories.HelpDeskAgent
    };

    /// <summary>
    /// Tool name and the <c>ReadOnly</c> flag declared on the attribute.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, bool ReadOnly)> KnownTools =
    [
        ("cms.get_site_context", true),
        ("cms.list_blocks", true),
        ("cms.list_pages", true),
        ("cms.get_page", true),
        ("cms.get_section", true),
        ("cms.list_tags", true),
        ("cms.media.search", true),
        ("cms.media.describe", true),
        ("cms.media.usage", true),
        ("cms.seo.audit", true),
        ("cms.audit.accessibility", true),
        ("cms.audit.performance", true),
        ("cms.analytics.summary", true),
        ("cms.engagement.pending", true),
        ("cms.patch_page_section", false),
        ("cms.insert_section", false),
        ("cms.save_page_draft", false),
        ("cms.save_translation_draft", false),
        ("cms.seo.save_draft_meta", false),
        ("cms.engagement.draft_reply", false),
        ("cms.media.request_upload", false),
        ("cms.media.propose_generate", false),
        ("cms.media.promote_attachment", false),
        ("cms.propose_style_change", false),
        ("cms.save_site_draft", false),
        ("cms.propose_css_cleanup", false),
        ("cms.redirect.propose", false),
        ("cms.import_from_url", false),
        ("cms.publish_page", false),
        ("forms.get_designer_catalog", true),
        ("forms.get_definition", true),
        ("forms.create_definition", false),
        ("forms.update_definition", false),
        ("forms.list_forms", true),
        ("forms.describe_form", true),
        ("forms.query_records", true),
        ("forms.get_record", true),
        ("forms.create_record", false),
        ("forms.update_record", false),
        ("forms.ask_user", false),
        ("forms.fill_field", false),
        ("forms.get_fill_state", true),
        ("forms.submit_form", false),
        ("finance.list_payments", true),
        ("finance.get_payment", true),
        ("finance.list_payment_attempts", true),
        ("finance.list_gateways_masked", true),
        ("finance.list_wallets", true),
        ("finance.get_wallet", true),
        ("finance.list_invoices", true),
        ("finance.get_invoice", true),
        ("helpdesk.kb.search_project_guidance", true),
        ("helpdesk.kb.get_article_evidence", true),
        ("contacts.send_onboarding_otp", false),
        ("contacts.verify_onboarding_otp", false),
        ("contacts.register_onboarded_user", false),
        ("contacts.complete_onboarding", false),
        ("calendar.search_events", true),
        ("calendar.create_event", false),
        ("calendar.move_event", false),
        ("calendar.cancel_event", false),
        ("calendar.move_occurrence", false),
        ("calendar.cancel_occurrence", false),
        ("calendar.get_free_busy", true),
        ("calendar.find_free_slots", true),
        ("calendar.get_current_time", true),
        ("calendar.test_availability", true),
        ("calendar.list_calendars", true),
        ("calendar.get_working_hours", true),
        ("identity.search_users", true),
        ("identity.get_user", true),
        ("identity.get_user_roles", true),
        ("identity.list_roles", true),
        ("identity.get_ou_tree", true),
        ("identity.search_security_logs", true),
        ("audit.search_logs", true),
        ("audit.get_log", true),
        ("audit.search_entity_changes", true),
        ("audit.get_entity_change", true),
        ("jobs.search", true),
        ("jobs.get", true),
        ("shortlinks.list", true),
        ("shortlinks.get", true),
        ("shortlinks.get_analytics", true),
        ("tags.search", true),
        ("tags.get", true),
        ("tags.list_by_scope", true),
        ("tags.get_links_by_tag", true),
        ("tags.get_tags_by_entity", true),
        ("tenants.list", true),
        ("tenants.get", true),
        ("tenants.get_summary", true),
        ("ai.list_workspaces", true),
        ("ai.get_workspace_readiness", true),
        ("ai.list_model_capabilities", true),
        ("ai.get_rag_availability", true),
        ("ai.get_mcp_catalog_summary", true),
        ("saas.list_plans", true),
        ("saas.get_plan", true),
        ("saas.get_subscription", true),
        ("saas.list_tenant_requests", true),
        ("saas.get_tenant_request", true),
        ("memory.remember", false),
        ("memory.forget", false)
    ];

    public static IReadOnlyList<string> PublishClassToolNames { get; } = new[] { "cms.publish_page" };

    public static McpToolEffect EffectOf(string toolName, bool readOnly)
    {
        if (IsPublishClass(toolName))
        {
            return McpToolEffect.Write;
        }

        if (!string.IsNullOrWhiteSpace(toolName) && DraftTools.Contains(toolName))
        {
            return McpToolEffect.Draft;
        }

        return readOnly ? McpToolEffect.Read : McpToolEffect.Write;
    }

    public static AgentToolModel DescribeKnown(string toolName)
    {
        foreach (var known in KnownTools)
        {
            if (string.Equals(known.Name, toolName, StringComparison.OrdinalIgnoreCase))
            {
                return Describe(known.Name, known.ReadOnly);
            }
        }

        return Describe(toolName, readOnly: false);
    }

    public static string? CategoryOf(string? toolName)
    {
        if (string.IsNullOrWhiteSpace(toolName))
        {
            return null;
        }

        return Categories.TryGetValue(toolName, out var category) ? category : null;
    }

    public static bool IsPublishClass(string? toolName)
    {
        return !string.IsNullOrWhiteSpace(toolName)
            && PublishClassToolNames.Contains(toolName, StringComparer.OrdinalIgnoreCase);
    }

    public static AgentToolModel Describe(string toolName, bool readOnly, bool requiresPermission = false, string? permissionName = null)
    {
        return new AgentToolModel
        {
            Name = toolName,
            Effect = EffectOf(toolName, readOnly),
            Category = CategoryOf(toolName),
            IsPublishClass = IsPublishClass(toolName),
            RequiresPermission = requiresPermission,
            PermissionName = permissionName,
            DescriptionIsTrusted = DescriptionsAreTrusted
        };
    }
}
