using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Shouldly;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public class ChatAgentTurnPlannerTests
{
    [Fact]
    public void English_banner_asks_once_then_calls_the_site_builder_runtime()
    {
        var first = ChatAgentTurnPlanner.Plan(Request("Urgent banner on landing for the spring sale"));
        first.Kind.ShouldBe(ChatAgentTurnKind.Confirm);
        first.HooshvareKey.ShouldBe(PlatformHooshvareKeys.CMSSiteBuilder);
        first.Question.ShouldNotBeNull();
        first.Question!.CorrelationKey.ShouldBe(ChatAgentSessionKeys.Confirm(PlatformHooshvareKeys.CMSSiteBuilder));
        first.Question.Prompt.ShouldContain("CMS SiteBuilder");
        first.CallsRuntime.ShouldBeFalse();

        var second = ChatAgentTurnPlanner.Plan(Request(
            "Urgent banner on landing for the spring sale",
            confirmed: new HashSet<string>(StringComparer.Ordinal) { PlatformHooshvareKeys.CMSSiteBuilder }));
        second.Kind.ShouldBe(ChatAgentTurnKind.Execute);
        second.CallsRuntime.ShouldBeTrue();
        second.HooshvareKey.ShouldBe(PlatformHooshvareKeys.CMSSiteBuilder);
        second.ToolName.ShouldBe(ChatAgentTurnPlanner.DraftToolName);
        second.MetadataJson.ShouldNotBeNull();
        second.MetadataJson.ShouldContain("landing-page");
        second.MetadataJson.ShouldContain("landing");
        second.MetadataJson.ShouldContain("en");
    }

    [Fact]
    public void Persian_banner_confirms_in_persian_then_executes()
    {
        var first = ChatAgentTurnPlanner.Plan(Request("بنر فوری برای صفحه فرود", culture: "fa"));
        first.Kind.ShouldBe(ChatAgentTurnKind.Confirm);
        first.Question!.Prompt.ShouldContain("سازنده سایت");

        var second = ChatAgentTurnPlanner.Plan(Request(
            "بنر فوری برای صفحه فرود",
            culture: "fa",
            confirmed: new HashSet<string>(StringComparer.Ordinal) { PlatformHooshvareKeys.CMSSiteBuilder }));
        second.Kind.ShouldBe(ChatAgentTurnKind.Execute);
        second.CallsRuntime.ShouldBeTrue();
        second.MetadataJson!.ShouldContain("fa");
    }

    [Fact]
    public void Banner_misses_when_the_site_feature_is_off()
    {
        var plan = ChatAgentTurnPlanner.Plan(Request("بنر صفحه فرود", culture: "fa", cms: false));
        plan.Kind.ShouldBe(ChatAgentTurnKind.Miss);
        plan.MissReason.ShouldBe(ChatAgentMissReason.CmsFeatureOff);
        plan.Message.ShouldNotBeNull();
        plan.Message!.ShouldContain("قابلیت سایت‌ساز");
        plan.CallsRuntime.ShouldBeFalse();
    }

    [Fact]
    public void Banner_misses_when_no_hooshvare_matches()
    {
        var plan = ChatAgentTurnPlanner.Plan(Request(
            "بنر صفحه فرود",
            culture: "fa",
            includeSiteBuilder: false));
        plan.Kind.ShouldBe(ChatAgentTurnKind.Miss);
        plan.MissReason.ShouldBe(ChatAgentMissReason.NoMatchingHooshvare);
        plan.Message.ShouldNotBeNull();
        plan.Message!.ShouldContain("هوشواره‌ای");
    }

    [Fact]
    public void A_hooshvare_outside_the_routed_agent_is_refused()
    {
        var plan = ChatAgentTurnPlanner.Plan(Request(
            "Please answer this",
            requested: "SufiFinance:Wallet",
            routed: ProductAgentKeys.Cms));
        plan.Kind.ShouldBe(ChatAgentTurnKind.Refused);
        plan.MissReason.ShouldBe(ChatAgentMissReason.NotOnAllowlist);
        plan.CallsRuntime.ShouldBeFalse();
    }

    [Fact]
    public void Publish_waits_for_approval_and_then_calls_the_runtime()
    {
        var confirmed = new HashSet<string>(StringComparer.Ordinal) { PlatformHooshvareKeys.CMSSiteBuilder };
        var waiting = ChatAgentTurnPlanner.Plan(Request(
            "publish the urgent banner on landing",
            confirmed: confirmed));
        waiting.Kind.ShouldBe(ChatAgentTurnKind.AwaitApproval);
        waiting.CallsRuntime.ShouldBeFalse();
        waiting.PublishRequested.ShouldBeTrue();

        var approved = ChatAgentTurnPlanner.Plan(Request(
            "publish the urgent banner on landing",
            confirmed: confirmed,
            publishApproved: true));
        approved.Kind.ShouldBe(ChatAgentTurnKind.Execute);
        approved.CallsRuntime.ShouldBeTrue();
        approved.ToolName.ShouldBe(ChatAgentTurnPlanner.PublishToolName);
    }

    [Theory]
    [InlineData("ar", "منشئ الموقع", "هل أستخدم")]
    [InlineData("es", "Creador del sitio", "¿Uso")]
    public void Arabic_and_spanish_banner_prompts_stay_in_the_user_culture(string culture, string displayName, string promptStart)
    {
        var plan = ChatAgentTurnPlanner.Plan(Request(
            "Urgent banner on landing for the spring sale",
            culture: culture));
        plan.Kind.ShouldBe(ChatAgentTurnKind.Confirm);
        plan.Question.ShouldNotBeNull();
        plan.Question!.Prompt.ShouldStartWith(promptStart);
        plan.Question.Prompt.ShouldContain(displayName);
        plan.Question.Prompt.ShouldNotContain("سازنده سایت");
        plan.Question.Prompt.ShouldNotContain("موافقید");
    }

    [Theory]
    [InlineData("ar", "لافتة عاجلة لصفحة الهبوط")]
    [InlineData("es", "Banner urgente en la página de aterrizaje")]
    public void Arabic_and_spanish_banner_requests_confirm_in_the_user_culture(string culture, string text)
    {
        var plan = ChatAgentTurnPlanner.Plan(Request(text, culture: culture));
        plan.Kind.ShouldBe(ChatAgentTurnKind.Confirm);
        plan.HooshvareKey.ShouldBe(PlatformHooshvareKeys.CMSSiteBuilder);
        plan.Question.ShouldNotBeNull();
        plan.Question!.Prompt.ShouldNotContain("سازنده سایت");
    }

    [Theory]
    [InlineData("ar", "انشر اللافتة على صفحة الهبوط")]
    [InlineData("es", "Publica el banner en la página de aterrizaje")]
    public void Arabic_and_spanish_publish_requests_wait_for_approval(string culture, string text)
    {
        var confirmed = new HashSet<string>(StringComparer.Ordinal) { PlatformHooshvareKeys.CMSSiteBuilder };
        var waiting = ChatAgentTurnPlanner.Plan(Request(text, culture: culture, confirmed: confirmed));
        waiting.Kind.ShouldBe(ChatAgentTurnKind.AwaitApproval);
        waiting.PublishRequested.ShouldBeTrue();
        waiting.CallsRuntime.ShouldBeFalse();
    }

    [Fact]
    public void A_greeting_calls_the_home_agent_and_leaves_the_everyday_assistant_alone()
    {
        var plan = ChatAgentTurnPlanner.Plan(Request("hello"));
        plan.Kind.ShouldBe(ChatAgentTurnKind.Direct);
        plan.HooshvareKey.ShouldBe(PlatformHooshvareKeys.ChatHomeAgent);
        plan.ProductAgentKey.ShouldBe(ProductAgentKeys.Chat);
        plan.CallsRuntime.ShouldBeTrue();
        plan.Question.ShouldBeNull();
        plan.HooshvareKey.ShouldNotBe(PlatformHooshvareKeys.ChatPublicAssistant);
    }

    [Fact]
    public void Audit_detail_names_the_user_agent_hooshvare_and_draft()
    {
        var userId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var detail = ChatAgentAudit.Detail(userId, ProductAgentKeys.Cms, PlatformHooshvareKeys.CMSSiteBuilder, "page-1");
        detail.ShouldContain("user=" + userId.ToString("D"));
        detail.ShouldContain("agent=" + ProductAgentKeys.Cms);
        detail.ShouldContain("hooshvare=" + PlatformHooshvareKeys.CMSSiteBuilder);
        detail.ShouldContain("draftOrPage=page-1");
        ChatAgentAudit.TryReadDraftOrPage(detail).ShouldBe("page-1");
    }

    [Fact]
    public void A_question_suspends_the_run_and_confirmation_is_audited_on_the_hooshvare_key()
    {
        var guids = SimpleGuidGenerator.Instance;
        var run = new AgentRun(
            guids.Create(),
            null,
            guids.Create(),
            "Urgent banner on landing",
            ProductAgentKeys.Cms,
            1,
            0,
            guids,
            ChatAgentSessionKeys.Turn(guids.Create(), guids.Create()),
            new[] { AgentRunStepKind.ToolCall });
        var messageId = guids.Create().ToString("D");
        run.SuspendForQuestion(
            ChatAgentSessionKeys.Confirm(PlatformHooshvareKeys.CMSSiteBuilder),
            messageId,
            DateTime.UtcNow,
            guids);
        run.Status.ShouldBe(AgentRunStatus.Suspended);
        run.PendingApprovalIdempotencyKey.ShouldBe(messageId);

        run.ApprovePending(DateTime.UtcNow, guids);
        run.RecordAudit(ChatAgentAudit.Confirmed, PlatformHooshvareKeys.CMSSiteBuilder, DateTime.UtcNow, guids);
        run.AuditTrail.ShouldContain(entry =>
            entry.Action == ChatAgentAudit.Confirmed
            && entry.Detail == PlatformHooshvareKeys.CMSSiteBuilder);
        ChatAgentSessionKeys.TryReadSession(run.RequestIdempotencyKey, out _).ShouldBeTrue();
    }

    private static ChatAgentTurnRequest Request(
        string text,
        string culture = "en",
        bool cms = true,
        string? requested = null,
        string? routed = null,
        bool publishApproved = false,
        IReadOnlySet<string>? confirmed = null,
        bool includeSiteBuilder = true)
    {
        var hooshvares = new List<AgentCatalogHooshvare>
        {
            new()
            {
                Key = PlatformHooshvareKeys.ChatHomeAgent,
                SourceModule = "SufiCom.Chat",
                Kind = HooshvareKind.Agent,
                RequiredFeatureName = SufiAiHooshvaresFeatures.Agents,
                IsEnabled = true
            },
            new()
            {
                Key = PlatformHooshvareKeys.ChatPublicAssistant,
                SourceModule = "SufiCom.Chat",
                Kind = HooshvareKind.Assistant,
                IsEnabled = true
            },
            new()
            {
                Key = "SufiFinance:Wallet",
                SourceModule = "SufiFinance.Wallet",
                Kind = HooshvareKind.Assistant,
                IsEnabled = true
            }
        };
        if (includeSiteBuilder)
        {
            hooshvares.Add(new AgentCatalogHooshvare
            {
                Key = PlatformHooshvareKeys.CMSSiteBuilder,
                SourceModule = "SufiCMS",
                Kind = HooshvareKind.Copilot,
                RequiredFeatureName = ChatAgentTurnPlanner.CmsHooshvareFeature,
                IsEnabled = true
            });
        }

        return new ChatAgentTurnRequest
        {
            Text = text,
            Culture = culture,
            CmsProductEnabled = cms,
            RequestedHooshvareKey = requested,
            RoutedAgentKey = routed,
            PublishApproved = publishApproved,
            PageId = "landing-page",
            EnabledFeatures = new HashSet<string>(StringComparer.Ordinal)
            {
                SufiAiHooshvaresFeatures.Agents,
                ChatAgentTurnPlanner.CmsHooshvareFeature
            },
            ConfirmedHooshvareKeys = confirmed ?? new HashSet<string>(StringComparer.Ordinal),
            Hooshvares = hooshvares
        };
    }
}
