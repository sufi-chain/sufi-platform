using Bunit;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

public class GlobalAiLauncherTests
{
    [Theory]
    [InlineData(false, true, "/panel/home", false, false)]
    [InlineData(true, false, "/panel/home", false, false)]
    [InlineData(true, true, "/", false, false)]
    [InlineData(true, true, "/about", false, false)]
    [InlineData(true, true, "/panel/home", true, false)]
    [InlineData(true, true, "/panel/home", false, true)]
    [InlineData(true, true, "/panel/ai/agents", false, false)]
    [InlineData(true, true, "/panel/ai/agents/home", false, false)]
    [InlineData(true, true, "/panel/admin/cms/site", false, false)]
    [InlineData(true, true, "/panel/forms/records", false, false)]
    [InlineData(true, true, "/panel/portal/calendar-pro", false, false)]
    [InlineData(true, true, "/panel/finance/payments", false, false)]
    public void Launcher_shows_only_for_a_signed_in_panel_user_with_permission(
        bool authenticated,
        bool hasAiPermission,
        string path,
        bool suppressed,
        bool expected)
    {
        Assert.Equal(expected, GlobalAiLauncherPolicy.CanShow(authenticated, hasAiPermission, path, suppressed));
    }

    [Theory]
    [InlineData("/panel/cms/analytics")]
    [InlineData("/panel/cms/onboarding")]
    [InlineData("/panel/admin/cms/site")]
    [InlineData("/panel/cms/engagement")]
    [InlineData("/panel/cms/seo")]
    [InlineData("/panel/admin/cms/content/11111111-1111-1111-1111-111111111111")]
    [InlineData("/panel/cms/content/11111111-1111-1111-1111-111111111111")]
    [InlineData("/panel/cms/pages/22222222-2222-2222-2222-222222222222")]
    [InlineData("/panel/admin/cms/section-templates/33333333-3333-3333-3333-333333333333")]
    [InlineData("/panel/forms/records")]
    [InlineData("/panel/forms/records/contact")]
    [InlineData("/panel/portal/calendar")]
    [InlineData("/panel/portal/calendar/mobile")]
    [InlineData("/panel/portal/calendar-pro")]
    [InlineData("/panel/portal/calendar-pro/mobile")]
    [InlineData("/panel/admin/ai/workspaces")]
    [InlineData("/panel/admin/saas/plans")]
    [InlineData("/panel/admin/saas/plans/new")]
    [InlineData("/panel/finance/wallets")]
    [InlineData("/panel/finance/payments")]
    [InlineData("/panel/finance/invoices")]
    [InlineData("/finance/transactions")]
    public void Pages_with_their_own_assistant_hide_the_global_launcher(string path)
    {
        Assert.True(GlobalAiLauncherPolicy.HasOwnAssistant(path));
        Assert.False(GlobalAiLauncherPolicy.CanShow(true, true, path, false));
    }

    [Theory]
    [InlineData("/panel/cms/pages")]
    [InlineData("/panel/admin/cms/section-templates")]
    [InlineData("/panel/admin/finance/payments/gateways")]
    [InlineData("/panel/finance/invoices/new")]
    [InlineData("/panel/home")]
    [InlineData("/panel/admin/ai/workspaces/new")]
    public void Neighbouring_panel_pages_keep_the_global_launcher(string path)
    {
        Assert.False(GlobalAiLauncherPolicy.HasOwnAssistant(path));
        Assert.True(GlobalAiLauncherPolicy.CanShow(true, true, path, false));
    }

    [Theory]
    [InlineData("fa", GlobalAiDock.Left)]
    [InlineData("fa-IR", GlobalAiDock.Left)]
    [InlineData("ar", GlobalAiDock.Left)]
    [InlineData("ar-SA", GlobalAiDock.Left)]
    [InlineData("en", GlobalAiDock.Right)]
    [InlineData("en-US", GlobalAiDock.Right)]
    [InlineData("es", GlobalAiDock.Right)]
    public void Rtl_cultures_dock_on_the_physical_left(string culture, GlobalAiDock dock)
    {
        Assert.Equal(dock, GlobalAiLauncherPolicy.Dock(culture));
    }

    [Fact]
    public void Page_aware_agents_are_listed_first()
    {
        var general = Agent("General", pageAware: false);
        var page = Agent("Pages", pageAware: true);
        var zebra = Agent("Zebra", pageAware: false);

        var ordered = GlobalAiLauncherPolicy.Order([zebra, general, page]);

        Assert.Equal(["Pages", "General", "Zebra"], ordered.Select(agent => agent.DisplayName).ToArray());
    }

    [Fact]
    public void Launcher_does_not_require_the_agents_feature()
    {
        Assert.True(GlobalAiLauncherPolicy.CanShow(true, true, "/panel/home", false, agentsEnabled: false, hasInboxAccess: false));
        Assert.False(GlobalAiLauncherPolicy.CanOpenChatAgent(agentsEnabled: false, hasInboxAccess: true, hasAgentsPermission: true));
        Assert.False(GlobalAiLauncherPolicy.CanOpenChatAgent(agentsEnabled: true, hasInboxAccess: true, hasAgentsPermission: false));
        Assert.True(GlobalAiLauncherPolicy.CanOpenChatAgent(agentsEnabled: true, hasInboxAccess: true, hasAgentsPermission: true));
    }

    [Fact]
    public void Widget_lists_only_hooshvares_for_the_current_page()
    {
        Assert.True(GlobalAiLauncherPolicy.RelatesToPage("/panel/cms/pages", "SufiCMS"));
        Assert.False(GlobalAiLauncherPolicy.RelatesToPage("/panel/cms/pages", "HelpDesk.Ticketing"));
        Assert.True(GlobalAiLauncherPolicy.RelatesToPage("/panel/admin/works/projects", "HelpDesk.Ticketing"));
        Assert.True(GlobalAiLauncherPolicy.RelatesToPage("/panel/finance/invoices/new", "SufiFinance.Invoicing"));
        Assert.False(GlobalAiLauncherPolicy.IsWidgetHooshvare(HooshvareKind.Agent));
        Assert.True(GlobalAiLauncherPolicy.IsWidgetHooshvare(HooshvareKind.Assistant));
    }

    [Fact]
    public void Drawer_keeps_one_session_per_hooshvare()
    {
        var state = new GlobalAiLauncherState();
        var hooshvareId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        state.Open();
        state.Select(hooshvareId);
        state.RememberSession(hooshvareId, sessionId);
        var transcript = state.TranscriptFor(hooshvareId);
        transcript.DraftMessage = "hello";

        Assert.True(state.IsOpen);
        Assert.Equal(hooshvareId, state.SelectedHooshvareId);
        Assert.Equal(sessionId, state.SessionFor(hooshvareId));
        Assert.Same(transcript, state.TranscriptFor(hooshvareId));
        Assert.Equal("hello", state.TranscriptFor(hooshvareId).DraftMessage);
    }

    [Fact]
    public void Suppression_hides_the_launcher_until_the_page_assistant_leaves()
    {
        var gate = new GlobalAiLauncherGate();
        Assert.False(gate.IsSuppressed);

        var scope = gate.Suppress();
        Assert.True(gate.IsSuppressed);
        Assert.False(GlobalAiLauncherPolicy.CanShow(true, true, "/panel/home", gate.IsSuppressed));

        scope.Dispose();
        Assert.False(gate.IsSuppressed);
        Assert.True(GlobalAiLauncherPolicy.CanShow(true, true, "/panel/home", gate.IsSuppressed));
    }

    [Fact]
    public void Current_page_is_passed_as_route_and_page_context()
    {
        var context = GlobalAiLauncherPolicy.PageContext("/panel/home?tab=1");
        Assert.Equal("/panel/home", context["route"]);
        Assert.Equal("/panel/home", context["page"]);
    }

    [Fact]
    public void Anonymous_and_hidden_views_do_not_render_the_launcher()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<HooshvareGlobalLauncherView>(parameters => parameters
            .Add(component => component.Visible, false)
            .Add(component => component.OpenLabel, "Open assistants"));

        Assert.Empty(cut.FindAll("button.hooshvare-global-launcher__button"));
    }

    [Fact]
    public void One_related_hooshvare_opens_its_chat_and_several_are_listed()
    {
        using var ctx = new BunitContext();
        RenderFragment chat = builder => builder.AddMarkupContent(0, "<div class=\"agent-chat\">chat</div>");
        var one = ctx.Render<HooshvareGlobalLauncherView>(parameters => parameters
            .Add(component => component.Visible, true)
            .Add(component => component.DockLeft, true)
            .Add(component => component.DrawerOpen, true)
            .Add(component => component.Agents, new[] { Agent("Site builder", pageAware: true) })
            .Add(component => component.Selected, Agent("Site builder", pageAware: true))
            .Add(component => component.OpenLabel, "Open assistants")
            .Add(component => component.CloseLabel, "Close assistants")
            .Add(component => component.AgentsTitle, "Assistants")
            .Add(component => component.EmptyLabel, "No assistants are available.")
            .Add(component => component.Chat, chat));

        Assert.NotNull(one.Find(".hooshvare-global-launcher--left"));
        Assert.Equal("chat", one.Find(".agent-chat").TextContent);
        Assert.Empty(one.FindAll(".hooshvare-global-agents__name"));

        var several = ctx.Render<HooshvareGlobalLauncherView>(parameters => parameters
            .Add(component => component.Visible, true)
            .Add(component => component.DrawerOpen, true)
            .Add(component => component.Agents, new[] { Agent("Writer", pageAware: false), Agent("Site builder", pageAware: true) })
            .Add(component => component.OpenLabel, "Open assistants")
            .Add(component => component.EmptyLabel, "No assistants are available."));

        Assert.Equal(2, several.FindAll(".hooshvare-global-agents__name").Count);
    }

    [Fact]
    public void Loading_catalog_does_not_say_no_assistants_are_available()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<HooshvareGlobalLauncherView>(parameters => parameters
            .Add(component => component.Visible, true)
            .Add(component => component.DrawerOpen, true)
            .Add(component => component.Loading, true)
            .Add(component => component.OpenLabel, "Open assistants")
            .Add(component => component.EmptyLabel, "No assistants are available.")
            .Add(component => component.LoadingLabel, "Loading assistants…"));

        var text = cut.Find(".hooshvare-global-agents__empty").TextContent;
        Assert.Equal("Loading assistants…", text);
        Assert.DoesNotContain("No assistants are available.", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Loaded_empty_catalog_says_no_assistants_are_available()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<HooshvareGlobalLauncherView>(parameters => parameters
            .Add(component => component.Visible, true)
            .Add(component => component.DrawerOpen, true)
            .Add(component => component.Loading, false)
            .Add(component => component.OpenLabel, "Open assistants")
            .Add(component => component.EmptyLabel, "No assistants are available.")
            .Add(component => component.LoadingLabel, "Loading assistants…"));

        Assert.Equal("No assistants are available.", cut.Find(".hooshvare-global-agents__empty").TextContent);
    }

    [Fact]
    public void Page_launcher_loads_related_hooshvares_and_not_the_chat_agent()
    {
        var code = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalLauncher.razor.cs");
        var loading = code.IndexOf("_loading = true", StringComparison.Ordinal);
        var catalog = code.IndexOf("Catalog.GetListAsync", StringComparison.Ordinal);
        Assert.Contains("RelatesToPage", code, StringComparison.Ordinal);
        Assert.Contains("IsWidgetHooshvare", code, StringComparison.Ordinal);
        Assert.DoesNotContain("ChatHomeAgent", code, StringComparison.Ordinal);
        Assert.True(loading >= 0 && catalog > loading);
    }

    [Fact]
    public void Open_drawer_chats_with_the_page_hooshvare_and_answers_question_buttons()
    {
        var view = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalLauncherView.razor");
        var chat = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalPageChat.razor.cs");
        var agentChat = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalAgentChat.razor.cs");
        Assert.Contains("HooshvareGlobalAgentList", view, StringComparison.Ordinal);
        Assert.Contains("Runtime.SendAsync", chat, StringComparison.Ordinal);
        Assert.Contains("QuestionCards.AnswerAsync", chat, StringComparison.Ordinal);
        Assert.DoesNotContain("HandleUserMessageAsync", chat, StringComparison.Ordinal);
        var pageAnswer = chat.IndexOf("OnAnswerQuestionAsync", StringComparison.Ordinal);
        Assert.True(chat.IndexOf("Runtime.SendAsync", pageAnswer, StringComparison.Ordinal) > pageAnswer);
        Assert.Contains("HandleUserMessageAsync", agentChat, StringComparison.Ordinal);
        Assert.Contains("StartNewChatAsync", agentChat, StringComparison.Ordinal);
        Assert.Contains("GetByKeyAsync", agentChat, StringComparison.Ordinal);
        Assert.Contains("DeskHooshvareId", agentChat, StringComparison.Ordinal);
        Assert.Contains("JoinSessionAsync", agentChat, StringComparison.Ordinal);
        Assert.Contains("QuestionCards.AnswerAsync", agentChat, StringComparison.Ordinal);
        var agentAnswer = agentChat.IndexOf("OnAnswerQuestionAsync", StringComparison.Ordinal);
        Assert.True(agentChat.IndexOf("HandleUserMessageAsync", agentAnswer, StringComparison.Ordinal) > agentAnswer);
    }

    [Fact]
    public void Agent_desk_does_not_load_the_home_agent_hooshvare()
    {
        var page = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalAgentPage.razor.cs");
        var razor = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalAgentPage.razor");
        var orchestrator = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Agents/ChatAgentOrchestratorAppService.cs");
        var start = orchestrator.IndexOf("Task<ChatAgentTurnResultDto> DecideWithToolsAsync", StringComparison.Ordinal);
        var end = orchestrator.IndexOf("Task<HooshvareRuntimeResultDto> EnforceToolUseAsync", StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start);
        var turn = orchestrator[start..end];
        Assert.DoesNotContain("ChatHomeAgent", page, StringComparison.Ordinal);
        Assert.DoesNotContain("ChatHomeAgent", razor, StringComparison.Ordinal);
        Assert.DoesNotContain("ChatHomeAgent", turn, StringComparison.Ordinal);
        Assert.Contains("CompleteAgentTurnAsync", turn, StringComparison.Ordinal);
        var chat = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalAgentChat.razor.cs");
        Assert.Contains("ChatAgentSessionStamp.AgentKey", chat, StringComparison.Ordinal);
        Assert.DoesNotContain("AssistantId", chat, StringComparison.Ordinal);
    }

    [Fact]
    public void Confirmation_card_is_raised_after_the_user_prompt_is_saved()
    {
        var orchestrator = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Agents/ChatAgentOrchestratorAppService.cs");
        var confirm = orchestrator.IndexOf("Chat agent confirmation card", StringComparison.Ordinal);
        Assert.True(confirm > 0);
        var save = orchestrator.IndexOf("SaveTranscriptAsync(input, null)", confirm, StringComparison.Ordinal);
        var raise = orchestrator.IndexOf("QuestionCards.RaiseAsync", confirm, StringComparison.Ordinal);
        Assert.True(save > confirm && raise > save);
    }

    [Fact]
    public void English_view_docks_on_the_physical_right()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<HooshvareGlobalLauncherView>(parameters => parameters
            .Add(component => component.Visible, true)
            .Add(component => component.DockLeft, false)
            .Add(component => component.OpenLabel, "Open assistants"));

        Assert.NotNull(cut.Find(".hooshvare-global-launcher--right"));
        var css = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalLauncherView.razor.css");
        Assert.Contains(".hooshvare-global-launcher--left", css, StringComparison.Ordinal);
        Assert.Contains("left: 1.25rem;", css, StringComparison.Ordinal);
        Assert.Contains(".hooshvare-global-launcher--right", css, StringComparison.Ordinal);
        Assert.Contains("right: 1.25rem;", css, StringComparison.Ordinal);
        Assert.DoesNotContain("inset-inline", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Placeholder_icon_lives_in_one_shared_component()
    {
        var icon = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareLauncherIcon.razor");
        var view = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalLauncherView.razor");
        Assert.Contains("<svg", icon, StringComparison.Ordinal);
        Assert.Contains("<HooshvareLauncherIcon />", view, StringComparison.Ordinal);
    }

    [Fact]
    public void Panel_module_registers_one_launcher_and_the_public_module_does_not()
    {
        var panel = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/SufiAIHooshvareBlazorModule.cs");
        var publicModule = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/SufiAIHooshvareBlazorPublicModule.cs");
        Assert.Contains("IAiLauncherSuppression", publicModule, StringComparison.Ordinal);
        Assert.Contains("LogWarning", Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareGlobalLauncher.razor.cs"), StringComparison.Ordinal);
        Assert.Contains("options.Add<HooshvareGlobalLauncher>()", panel, StringComparison.Ordinal);
        Assert.Equal(1, Count(panel, "options.Add<HooshvareGlobalLauncher>()"));
        Assert.DoesNotContain("DynamicLayoutComponentOptions", publicModule, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_launcher_string_is_localized_in_fa_en_ar_and_es()
    {
        string[] keys =
        [
            "Hooshvare:GlobalLauncher",
            "Hooshvare:GlobalLauncherClose",
            "Hooshvare:GlobalAgents",
            "Hooshvare:GlobalAgentsEmpty",
            "Hooshvare:GlobalAgentsLoading",
            "Hooshvare:OpenFullPage",
            "Hooshvare:GlobalAllAgents"
        ];
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = Read($"modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared/Localization/SufiAIHooshvare/{culture}.json");
            foreach (var key in keys)
            {
                Assert.Contains($"\"{key}\"", json, StringComparison.Ordinal);
            }
        }
    }

    private static GlobalAiAgentChoice Agent(string name, bool pageAware) => new()
    {
        Id = Guid.NewGuid(),
        Key = name,
        DisplayName = name,
        PageAware = pageAware
    };

    private static int Count(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string Read(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
