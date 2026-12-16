using System.Text;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// The platform picture for one desk turn, with only the tools registered for that turn.
/// </summary>
public static class ChatAgentPlatformMap
{
    private sealed record Area(string Title, string Picture);

    private static readonly Dictionary<string, Area> Areas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cms"] = new(
            "Site",
            "The public site. Pages, posts, templates, and partials are HTML drafts, with optional CSS and JavaScript, in Persian, English, Arabic, or Spanish. Read the design system, pages, sections, blocks, tags, media, SEO, accessibility, performance, analytics, and pending comments. A page or translation save stores a draft. Uploads, generated images, style changes, site drafts, redirects, and imports from a URL stay proposals until a person confirms them."),
        ["calendar"] = new(
            "Calendar",
            "Calendars, the current time, working hours, free/busy, free slots, and availability. Search, create, move, and cancel events, including one occurrence of a repeating event. A reminder exists only after an event or a desk routine is saved."),
        ["contacts"] = new(
            "People",
            "Contact sign-up: send a verification code, check it, create the account, and finish the contact."),
        ["crm"] = new(
            "People",
            "The relationship record: search and create contacts. Companies, pipelines, stages, deals, and activities are part of this product when that feature is on. Forecasting and quotes are not."),
        ["forms"] = new(
            "Forms",
            "Form definitions and submitted records. List and describe forms, open a definition, and build or update a draft definition from the field catalog. Query, open, create, and update records against the published schema. Filling a form with the person is a question, a field value, the current fill state, and a submit. A site page embeds a form by its key; the form still owns the answers. Import and export run later as background jobs into the file manager."),
        ["helpdesk"] = new(
            "Support",
            "Support projects. Search published help articles and read a bounded passage as evidence. Search, create, and assign tickets. Summarize a board, find stuck or overdue work, and suggest how to rebalance it. Board tools only read the board: they cannot move, close, or change a card's column. Assigning a ticket changes the person, not the column. There is no helpdesk budget tool on this desk. Articles are markdown with versions and translations. Tickets have comments, priority, queues, SLA, and routing. Live chat can continue a visitor conversation or become a ticket."),
        ["finance"] = new(
            "Finance",
            "List and open payments, payment attempts, masked gateways, wallets, and invoices. An amount is a decimal plus a currency code. History is append-only, and a correction is a reversal. Helpdesk project budgets are a page in the panel, not these tools. Report only the money these tools return."),
        ["agent"] = new(
            "Agent desk",
            "This desk for the signed-in user. You are already this agent: call agent.create only when they ask for a new agent. Save a skill, or save or pause a routine, on this agent. A routine's Instruction is their sentence, and Hour and Minute are the clock they named. A routine is a saved instruction, not a calendar event. After a save succeeds, do not ask them to confirm it."),
        ["memory"] = new(
            "Memory",
            "Notes for this person and this agent. Call memory.remember to store a fact they asked you to keep. Call memory.forget to erase one. Never say a note was saved or forgotten unless that tool returned success."),
        ["chat"] = new(
            "Conversation",
            "This conversation. When the person must choose, or a detail is still missing, post selectable buttons with the button tool. Do not ask that question as a sentence. A markdown list is not a choice."),
        ["identity"] = new(
            "Identity",
            "Users, their roles, the role list, the organization-unit tree, and security logs. This is read access for the signed-in person's permissions."),
        ["saas"] = new(
            "Plans",
            "Hosted plans and the subscription, plus requests to open a tenant."),
        ["tenants"] = new(
            "Tenants",
            "The organizations on this host, and a summary of one tenant. A tenant is the boundary around that organization's data."),
        ["audit"] = new(
            "Audit",
            "Audit logs and entity changes. Use these for what changed, who did it, and when."),
        ["jobs"] = new(
            "Background work",
            "Background jobs and one job's detail. Imports, exports, and retries appear here after they are queued."),
        ["ai"] = new(
            "AI workspaces",
            "The model workspaces on this host: readiness, model capabilities, whether retrieval is available, and a summary of the tool catalog."),
        ["tags"] = new(
            "Tags",
            "Shared labels. Search tags, open one, list a scope, and see which records a tag or a record is linked to."),
        ["shortlinks"] = new(
            "Short links",
            "Short links and their click analytics."),
        ["file"] = new("Files", "Folders, uploads, images, and documents. Site media and form files live here."),
        ["files"] = new("Files", "Folders, uploads, images, and documents. Site media and form files live here."),
        ["menu"] = new("Menus", "The navigation in the panel and on the public site."),
        ["menus"] = new("Menus", "The navigation in the panel and on the public site."),
        ["localization"] = new("Languages", "Localized text for the workspace."),
        ["branding"] = new("Branding", "The organization name, logo, and colors."),
        ["dashboard"] = new("Dashboard", "The panel home: counts the person may see, and their shortcuts.")
    };

    private static readonly Dictionary<string, string> ToolTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cms.get_site_context"] = "Read site design system",
        ["cms.list_blocks"] = "List dynamic blocks",
        ["cms.list_pages"] = "List pages",
        ["cms.get_page"] = "Read page",
        ["cms.get_section"] = "Read page section",
        ["cms.list_tags"] = "List tags",
        ["cms.media.search"] = "Search media",
        ["cms.media.describe"] = "Describe media",
        ["cms.media.usage"] = "Media usage",
        ["cms.seo.audit"] = "SEO audit",
        ["cms.audit.accessibility"] = "Accessibility audit",
        ["cms.audit.performance"] = "Performance audit",
        ["cms.analytics.summary"] = "Analytics summary",
        ["cms.engagement.pending"] = "Pending comments",
        ["cms.patch_page_section"] = "Patch page section",
        ["cms.insert_section"] = "Insert section",
        ["cms.save_page_draft"] = "Save page draft",
        ["cms.save_translation_draft"] = "Save translation draft",
        ["cms.seo.save_draft_meta"] = "Save SEO text",
        ["cms.engagement.draft_reply"] = "Draft comment reply",
        ["cms.media.request_upload"] = "Request upload",
        ["cms.media.propose_generate"] = "Propose image generation",
        ["cms.media.promote_attachment"] = "Save attachment to media",
        ["cms.propose_style_change"] = "Propose style change",
        ["cms.propose_css_cleanup"] = "Propose CSS cleanup",
        ["cms.save_site_draft"] = "Propose site draft",
        ["cms.publish_page"] = "Publish page",
        ["cms.redirect.propose"] = "Propose redirect",
        ["cms.import_from_url"] = "Import from URL",
        ["calendar.list_calendars"] = "List calendars",
        ["calendar.get_current_time"] = "Get current time",
        ["calendar.get_working_hours"] = "Get working hours",
        ["calendar.get_free_busy"] = "Get free/busy",
        ["calendar.find_free_slots"] = "Find free slots",
        ["calendar.search_events"] = "Search events",
        ["calendar.create_event"] = "Create event",
        ["calendar.move_event"] = "Move event",
        ["calendar.move_occurrence"] = "Move one occurrence",
        ["calendar.cancel_event"] = "Cancel event",
        ["calendar.cancel_occurrence"] = "Cancel one occurrence",
        ["calendar.test_availability"] = "Test availability",
        ["forms.list_forms"] = "List forms",
        ["forms.describe_form"] = "Describe form",
        ["forms.query_records"] = "Search records",
        ["forms.get_record"] = "Open record",
        ["forms.create_record"] = "Create record",
        ["forms.update_record"] = "Update record",
        ["forms.get_designer_catalog"] = "Form designer catalog",
        ["forms.get_definition"] = "Open form definition",
        ["forms.create_definition"] = "Build draft form",
        ["forms.update_definition"] = "Update draft form",
        ["forms.ask_user"] = "Ask the person",
        ["forms.fill_field"] = "Fill a field",
        ["forms.get_fill_state"] = "Read the fill state",
        ["forms.submit_form"] = "Submit the form",
        ["contacts.send_onboarding_otp"] = "Send verification code",
        ["contacts.verify_onboarding_otp"] = "Check verification code",
        ["contacts.register_onboarded_user"] = "Create account",
        ["contacts.complete_onboarding"] = "Finish sign-up",
        ["crm.search_contacts"] = "Search contacts",
        ["crm.create_contact"] = "Create contact",
        ["helpdesk.kb.search_project_guidance"] = "Search help articles",
        ["helpdesk.kb.get_article_evidence"] = "Read an article passage",
        ["helpdesk.search_tickets"] = "Search tickets",
        ["helpdesk.create_ticket"] = "Create ticket",
        ["helpdesk.assign_ticket"] = "Assign ticket",
        ["helpdesk.ticketing.board.summarize"] = "Summarize the board",
        ["helpdesk.ticketing.board.find_stuck"] = "Find stuck or overdue tickets",
        ["helpdesk.ticketing.board.suggest_rebalance"] = "Suggest rebalancing the board",
        ["finance.list_payments"] = "List payments",
        ["finance.get_payment"] = "Open a payment",
        ["finance.list_payment_attempts"] = "List payment attempts",
        ["finance.list_gateways_masked"] = "List gateways",
        ["finance.list_wallets"] = "List wallets",
        ["finance.get_wallet"] = "Open a wallet",
        ["finance.list_invoices"] = "List invoices",
        ["finance.get_invoice"] = "Open an invoice",
        ["chat.ask_with_buttons"] = "Ask with choices",
        ["agent.create"] = "Create an agent",
        ["memory.remember"] = "Remember a fact",
        ["memory.forget"] = "Forget a fact",
        ["agent.read_skill"] = "Read a skill",
        ["agent.save_skill"] = "Save a skill",
        ["agent.save_routine"] = "Save a routine",
        ["agent.pause_routine"] = "Pause a routine",
        ["identity.search_users"] = "Search users",
        ["identity.get_user"] = "Open a user",
        ["identity.get_user_roles"] = "Read a user's roles",
        ["identity.list_roles"] = "List roles",
        ["identity.get_ou_tree"] = "Read the organization tree",
        ["identity.search_security_logs"] = "Search security logs",
        ["saas.list_plans"] = "List plans",
        ["saas.get_plan"] = "Open a plan",
        ["saas.get_subscription"] = "Open the subscription",
        ["saas.list_tenant_requests"] = "List tenant requests",
        ["saas.get_tenant_request"] = "Open a tenant request",
        ["tenants.list"] = "List tenants",
        ["tenants.get"] = "Open a tenant",
        ["tenants.get_summary"] = "Summarize a tenant",
        ["audit.search_logs"] = "Search audit logs",
        ["audit.get_log"] = "Open an audit log",
        ["audit.search_entity_changes"] = "Search entity changes",
        ["audit.get_entity_change"] = "Open an entity change",
        ["jobs.search"] = "Search background jobs",
        ["jobs.get"] = "Open a background job",
        ["ai.list_workspaces"] = "List AI workspaces",
        ["ai.get_workspace_readiness"] = "Read workspace readiness",
        ["ai.list_model_capabilities"] = "List model capabilities",
        ["ai.get_rag_availability"] = "Check retrieval availability",
        ["ai.get_mcp_catalog_summary"] = "Summarize the tool catalog",
        ["tags.search"] = "Search tags",
        ["tags.get"] = "Open a tag",
        ["tags.list_by_scope"] = "List tags in a scope",
        ["tags.get_links_by_tag"] = "See records for a tag",
        ["tags.get_tags_by_entity"] = "See tags on a record",
        ["shortlinks.list"] = "List short links",
        ["shortlinks.get"] = "Open a short link",
        ["shortlinks.get_analytics"] = "Read short-link analytics"
    };

    private static readonly (string Title, string[] Prefixes)[] PlatformAreas =
    [
        ("Site", ["cms"]),
        ("Calendar", ["calendar"]),
        ("People", ["contacts", "crm"]),
        ("Forms", ["forms"]),
        ("Support", ["helpdesk"]),
        ("Finance", ["finance"]),
        ("Conversation", ["chat"]),
        ("Agent desk", ["agent"]),
        ("Memory", ["memory"]),
        ("Identity", ["identity"]),
        ("Plans", ["saas"]),
        ("Tenants", ["tenants"]),
        ("Audit", ["audit"]),
        ("Background work", ["jobs"]),
        ("AI workspaces", ["ai"]),
        ("Tags", ["tags"]),
        ("Short links", ["shortlinks"]),
        ("Files", ["file", "files"]),
        ("Menus", ["menu", "menus"]),
        ("Languages", ["localization"]),
        ("Branding", ["branding"]),
        ("Dashboard", ["dashboard"])
    ];

    public static string Describe(IEnumerable<string> toolNames)
    {
        var groups = (toolNames ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .GroupBy(Prefix, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var present = groups.Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var builder = new StringBuilder();
        builder.AppendLine("Sufi Platform is the business operating system for this organization. One sign-in and one permission model cover the public site, people, conversations, forms, support, the calendar, and money.");
        builder.AppendLine("The shared workspace also has users, roles, organization units, features, settings, tenants, plans, files, menus, tags, short links, languages (Persian, English, Arabic, and Spanish), branding, a dashboard, background jobs, and an audit trail. Email, SMS, and voice go out through communications. Care, stay, and ecommerce are not on this host.");
        builder.AppendLine("You act by calling tools. Facts and saved records come from tool results. Do not describe work that did not run.");
        builder.AppendLine();
        foreach (var group in groups)
        {
            var area = Resolve(group.Key);
            builder.AppendLine(area.Picture);
            builder.Append(area.Title);
            builder.Append(": ");
            builder.AppendLine(string.Join(", ", group
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Select(FormatTool)));
            builder.AppendLine();
        }

        var missing = PlatformAreas
            .Where(area => area.Prefixes.All(prefix => !present.Contains(prefix)))
            .Select(area => area.Title)
            .ToList();
        if (missing.Count > 0)
        {
            builder.Append("These parts of the platform have no tool on this turn, so you cannot read or change them from here: ");
            builder.Append(string.Join(", ", missing));
            builder.AppendLine(".");
        }

        return builder.ToString().Trim();
    }

    private static string FormatTool(string name)
    {
        return ToolTitles.TryGetValue(name, out var title)
            ? name + " — " + title
            : name;
    }

    private static string Prefix(string name)
    {
        var dot = name.IndexOf('.');
        return dot > 0 ? name[..dot] : name;
    }

    private static Area Resolve(string prefix)
    {
        return Areas.TryGetValue(prefix, out var area)
            ? area
            : new Area(prefix, prefix);
    }
}
