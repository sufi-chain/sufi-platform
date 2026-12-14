using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

public class ChatAgentBehaviorTests
{
    [Fact]
    public void Choice_request_and_markdown_menu_need_buttons()
    {
        Assert.False(ChatAgentBehavior.NeedsChoiceButtons("بهم پیشنهاد بده و من انتخاب کنم", null));
        Assert.True(ChatAgentBehavior.LooksLikeMenu("حتما:\n* صفحه اصلی\n* درباره ما\nکدام؟"));
        Assert.Equal(
            ["تقویم", "فرم‌ها"],
            ChatAgentBehavior.MenuLabels("کارها:\n- تقویم: رویداد\n- فرم‌ها: رکورد"));
        Assert.Equal("کارها:", ChatAgentBehavior.WithoutMenu("کارها:\n- تقویم: رویداد"));
        Assert.False(ChatAgentBehavior.LooksLikeMenu("یک جمله بدون فهرست."));
        Assert.True(ChatAgentBehavior.NeedsChoiceButtons(
            "خلاصه امروز را بفرست",
            "کدام را می‌خواهید: ایمیل، اخبار، یا کارها؟"));
        Assert.Equal(
            ["خلاصه ایمیل‌ها", "اخبار", "کارهای روز"],
            ChatAgentBehavior.ChoiceLabels("برای مثال: خلاصه ایمیل‌ها، اخبار، کارهای روز؟"));
        Assert.Equal(
            "رویداد ساخته شد.",
            ChatAgentBehavior.WithoutFollowUpQuestion("رویداد ساخته شد. آیا می‌خواهید این رویداد را تایید کنم؟"));
    }

    [Fact]
    public void A_saved_page_keeps_the_reply_and_adds_the_review_path()
    {
        var pageId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var linked = ChatAgentBehavior.WithReviewLink("بخش اضافه شد.", pageId, "بازبینی:");
        Assert.Contains("بخش اضافه شد.", linked, StringComparison.Ordinal);
        Assert.Contains(
            "/panel/cms/pages/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
            linked,
            StringComparison.Ordinal);
        var kept = ChatAgentBehavior.WithReviewLink("صفحه ساخته نشد.", pageId, "بازبینی:");
        Assert.Contains("صفحه ساخته نشد.", kept, StringComparison.Ordinal);
        Assert.Contains("/panel/cms/pages/", kept, StringComparison.Ordinal);
    }

    [Fact]
    public void Person_visible_sentences_live_in_localization_not_in_the_behavior_class()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Agents/ChatAgentBehavior.cs"));
        Assert.DoesNotContain("صفحه ساخته نشد", source, StringComparison.Ordinal);
        Assert.DoesNotContain("TwoLetter", source, StringComparison.Ordinal);
        Assert.DoesNotContain("MentionsPageCreate", source, StringComparison.Ordinal);
        var fa = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared/Localization/SufiAIHooshvare/fa.json"));
        var en = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared/Localization/SufiAIHooshvare/en.json"));
        Assert.Contains("\"Hooshvare:AgentPageNotCreated\": \"صفحه ساخته نشد", fa, StringComparison.Ordinal);
        Assert.Contains("\"Hooshvare:AgentScheduleNotSaved\": \"یادآوری ثبت نشد", fa, StringComparison.Ordinal);
        Assert.Contains("\"Hooshvare:AgentPageNotCreated\": \"The page was not created", en, StringComparison.Ordinal);
        Assert.Contains("\"Hooshvare:AgentPageListNotRead\": \"فهرست صفحه‌ها در این نوبت خوانده نشد.\"", fa, StringComparison.Ordinal);
    }

    [Fact]
    public void Reminder_needs_a_tool_and_failure_copy_says_it_was_not_saved()
    {
        Assert.Equal((9, 0), ChatAgentBehavior.ClockFromText("هر روز ساعت ۹ صبح خلاصه امروز را برایم بفرست"));
        Assert.False(ChatAgentBehavior.AsksToCreateAgent("هر روز ساعت ۹ صبح خلاصه امروز را برایم بفرست"));
        Assert.True(ChatAgentBehavior.AsksToCreateAgent("یک عامل جدید بساز"));
        Assert.False(ChatAgentBehavior.NeedsChoiceButtons(
            "تیکت را به ستون بعدی منتقل کن",
            "ستون فعلی را مشخص کنید؟"));
        Assert.False(ChatAgentBehavior.NeedsChoiceButtons(
            "بودجه پروژه را تغییر بده و یک صفحه بساز",
            "کدام را اول انجام بدهم؟"));
    }

    [Fact]
    public void Decision_model_narrows_a_clear_area_and_asks_with_a_known_menu()
    {
        Assert.Equal(ChatAgentDecision.Full.Mode, ChatAgentDecision.From(null, "fa").Mode);
        Assert.True(ChatAgentDecision.From(Choice("act", 0.4, "support", 0.95), "fa").FullCatalog);
        var act = ChatAgentDecision.From(Choice("act", 0.95, "support", 0.95), "fa");
        Assert.Equal("support", act.Area);
        Assert.Equal(
            ["helpdesk.search_tickets", "chat.ask_with_buttons"],
            ChatAgentBehavior.ToolsForArea(
                ["helpdesk.search_tickets", "calendar.create_event", "agent.create", "chat.ask_with_buttons"],
                act.Area));
        var routine = ChatAgentBehavior.ToolsForArea(
            ["agent.create", "agent.save_routine", "agent.pause_routine", "chat.ask_with_buttons"],
            "routine");
        Assert.DoesNotContain("agent.create", routine);
        Assert.Contains("agent.save_routine", routine);
        var ask = ChatAgentDecision.From(Choice("ask", 0.95, "support", 0.95), "fa");
        Assert.Equal(
            [ChatAgentBehavior.AskBoardKey, ChatAgentBehavior.AskTicketKey, ChatAgentBehavior.AskStuckKey],
            ask.AskLabels);
        Assert.True(ChatAgentDecision.From(Choice("answer", 0.95, "conversation", 0.2), "en").AnswerOnly);
        Assert.True(ChatAgentDecision.From(Choice("ask", 0.95, "conversation", 0.95), "fa").FullCatalog);
    }

    [Fact]
    public void Platform_map_names_the_live_tools_and_does_not_ask_for_another_hooshvare()
    {
        var map = ChatAgentPlatformMap.Describe(
        [
            "cms.save_page_draft",
            "calendar.create_event",
            "cms.save_page_draft"
        ]);

        Assert.Contains("business operating system", map, StringComparison.Ordinal);
        Assert.Contains("HTML drafts", map, StringComparison.Ordinal);
        Assert.Contains("users, roles, organization units", map, StringComparison.Ordinal);
        Assert.Contains("Site: cms.save_page_draft — Save page draft", map, StringComparison.Ordinal);
        Assert.Contains("Calendar: calendar.create_event — Create event", map, StringComparison.Ordinal);
        Assert.Contains("no tool on this turn", map, StringComparison.Ordinal);
        Assert.Contains("Files", map, StringComparison.Ordinal);
        Assert.Contains("Identity", map, StringComparison.Ordinal);
        Assert.DoesNotContain("hooshvare", map, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tool results", map, StringComparison.Ordinal);
    }

    [Fact]
    public void A_plain_reply_skips_tools_and_the_current_user_line_is_not_sent_twice()
    {
        Assert.True(ChatAgentBehavior.IsPlainReply("reply OK"));
        Assert.True(ChatAgentBehavior.IsPlainReply("بگو سلام"));
        Assert.False(ChatAgentBehavior.IsPlainReply("create a ticket for the outage"));
        var history = ChatAgentBehavior.WithoutRepeatedUserTail(
            [new HooshvareChatMessageDto { Role = "user", Content = "reply OK" }],
            "reply OK");
        Assert.Empty(history);
    }

    [Fact]
    public void Host_minimum_write_tools_pause_for_a_confirmation_card()
    {
        Assert.True(ChatAgentBehavior.HostMinimumPauses("calendar.create_event"));
        Assert.True(ChatAgentBehavior.HostMinimumPauses("helpdesk.create_ticket"));
        Assert.True(ChatAgentBehavior.HostMinimumPauses("cms.publish_page"));
        Assert.False(ChatAgentBehavior.HostMinimumPauses("helpdesk.search_tickets"));
        Assert.False(ChatAgentBehavior.HostMinimumPauses("chat.ask_with_buttons"));
        Assert.False(ChatAgentBehavior.HostMinimumPauses("cms.save_page_draft"));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }

    private static SystemOneDecisionResult Choice(string mode, double modeConfidence, string area, double areaConfidence)
    {
        return new SystemOneDecisionResult
        {
            Answers = new Dictionary<string, SystemOneAnswer>
            {
                ["mode"] = new() { Type = "choice", Choice = mode, Confidence = modeConfidence },
                ["area"] = new() { Type = "choice", Choice = area, Confidence = areaConfidence }
            }
        };
    }
}
