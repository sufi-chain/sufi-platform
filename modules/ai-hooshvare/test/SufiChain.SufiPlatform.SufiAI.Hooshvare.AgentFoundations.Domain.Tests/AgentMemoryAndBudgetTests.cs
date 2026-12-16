using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public class AgentMemoryAndBudgetTests
{
    private static readonly DateTime Now = new(2026, 10, 30, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void History_is_trimmed_to_the_token_budget()
    {
        var older = new WorkingMemoryMessage("user", new string('b', 80));
        var recent = new WorkingMemoryMessage("assistant", "hi");
        var result = WorkingMemoryBudget.Trim([older, recent], summary: null, incomingMessage: "ok", maxContextTokens: 40, hardStopPercent: 50);

        result.HardStop.ShouldBeFalse();
        result.DroppedMessages.ShouldBe(1);
        result.Messages.Count.ShouldBe(1);
        result.Messages[0].Content.ShouldBe("hi");
        result.EstimatedTokens.ShouldBeLessThanOrEqualTo(result.TokenBudget);
    }

    [Fact]
    public void Hard_stop_blocks_the_turn_when_the_newest_message_does_not_fit()
    {
        var huge = new string('a', 400);
        var result = WorkingMemoryBudget.Trim(
            [new WorkingMemoryMessage("user", huge)],
            summary: null,
            incomingMessage: huge,
            maxContextTokens: 10,
            hardStopPercent: 95);

        result.HardStop.ShouldBeTrue();
        result.Messages.Count.ShouldBe(0);
        result.EstimatedTokens.ShouldBeGreaterThan(result.TokenBudget);
    }

    [Fact]
    public void Facts_are_tenant_isolated_and_erase_removes_every_tier()
    {
        var catalog = new AgentMemoryCatalog();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var user = AgentMemorySubject.User(Guid.NewGuid());
        var other = AgentMemorySubject.User(Guid.NewGuid());
        var runId = Guid.NewGuid();
        var hooshvareId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        catalog.AddFact(tenantA, user, "city", "Shiraz", "chat", 0.9, expiresAt: null, Now);
        catalog.AddFact(tenantB, user, "city", "Tehran", "chat", 0.9, expiresAt: null, Now);
        catalog.AddEpisode(tenantA, user, "chat", "turn-1", "talked about Shiraz", Now);
        catalog.SetShared(tenantA, runId, user, "draft", "shared-note");
        catalog.SetWorking(tenantA, user, hooshvareId, sessionId, "working");
        catalog.AddFact(tenantA, other, "city", "Yazd", "chat", 0.4, expiresAt: null, Now);

        catalog.Facts(tenantB, user).Select(fact => fact.Value).ShouldBe(["Tehran"]);
        catalog.Facts(tenantA, user).Select(fact => fact.Value).ShouldBe(["Shiraz"]);
        catalog.Retrieve(tenantA, user, "city", Now).First().Text.ShouldBe("Shiraz");

        var erased = catalog.Erase(tenantA, user);
        erased.Removed.ShouldBe(4);
        erased.WorkingSessions.ShouldBe([(hooshvareId, sessionId)]);
        catalog.Facts(tenantA, user).ShouldBeEmpty();
        catalog.Episodes(tenantA, user).ShouldBeEmpty();
        catalog.GetShared(tenantA, runId, "draft").ShouldBeNull();
        catalog.Facts(tenantA, other).ShouldNotBeEmpty();
        catalog.Facts(tenantB, user).ShouldNotBeEmpty();
    }

    [Fact]
    public void Edition_ceiling_narrows_inherit_and_full()
    {
        AgentAccessPolicy.Effective(null, "Full").ShouldBeNull();
        AgentAccessPolicy.Effective(null, "Limited").ShouldBe(HooshvareAgentToolScopeValues.Limited);
        AgentAccessPolicy.Effective(HooshvareAgentToolScopeValues.Full, HooshvareAgentToolScopeValues.ReadOnly)
            .ShouldBe(HooshvareAgentToolScopeValues.ReadOnly);
        AgentAccessPolicy.Effective("limited", "Full").ShouldBe(HooshvareAgentToolScopeValues.Limited);
    }

    [Fact]
    public void Publish_audit_records_the_pending_action_and_whether_it_published()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        AgentPublishAudit.Json(id, published: false).ShouldBe("{\"pendingActionId\":\"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee\",\"published\":false}");
        AgentPublishAudit.Json(id, published: true).ShouldBe("{\"pendingActionId\":\"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee\",\"published\":true}");
    }

    [Fact]
    public void Caller_may_erase_their_own_user_subject_and_not_another_tenant_subject()
    {
        var userId = Guid.NewGuid();
        AgentMemoryCatalog.CallerMayErase(isTenantAdmin: false, userId, AgentMemorySubject.User(userId)).ShouldBeTrue();
        AgentMemoryCatalog.CallerMayErase(isTenantAdmin: false, userId, AgentMemorySubject.User(Guid.NewGuid())).ShouldBeFalse();
        AgentMemoryCatalog.CallerMayErase(isTenantAdmin: true, userId, AgentMemorySubject.Contact("c-1")).ShouldBeTrue();
        var desk = new AgentMemorySubject(AgentMemorySubject.ChatAgentKind, userId.ToString("D") + ":home");
        AgentMemoryCatalog.CallerMayErase(isTenantAdmin: false, userId, desk).ShouldBeTrue();
        AgentMemoryCatalog.CallerMayErase(isTenantAdmin: false, Guid.NewGuid(), desk).ShouldBeFalse();
    }

    [Fact]
    public void Ticket_chat_and_facts_stay_until_erase_even_when_a_policy_names_a_ttl()
    {
        var catalog = new AgentMemoryCatalog();
        var tenant = Guid.NewGuid();
        var user = AgentMemorySubject.User(Guid.NewGuid());
        var runId = Guid.NewGuid();
        var hooshvareId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        catalog.SetPolicy(tenant, new AgentMemoryPolicy
        {
            MaxEpisodicTtl = TimeSpan.FromDays(1),
            MaxSemanticTtl = TimeSpan.FromDays(1)
        });

        var fact = catalog.AddFact(tenant, user, "city", "Shiraz", "chat", 0.9, Now.AddDays(-10), Now);
        var chat = catalog.AddEpisode(tenant, user, AgentMemoryRetention.ChatSourceKind, "turn-1", "chat line", Now, Now.AddDays(1));
        var ticket = catalog.AddEpisode(tenant, user, AgentMemoryRetention.TicketSourceKind, "ticket-1", "ticket line", Now, Now.AddDays(-30));
        catalog.SetShared(tenant, runId, user, "draft", "shared-note");
        catalog.SetWorking(tenant, user, hooshvareId, sessionId, "working");

        fact.ExpiresAt.ShouldBeNull();
        chat.ExpiresAt.ShouldBe(AgentMemoryRetention.NoExpiry);
        ticket.ExpiresAt.ShouldBe(AgentMemoryRetention.NoExpiry);
        AgentMemoryRetention.EpisodeSourceKind("ticket-9").ShouldBe(AgentMemoryRetention.TicketSourceKind);
        AgentMemoryRetention.EpisodeSourceKind(" ").ShouldBe(AgentMemoryRetention.ChatSourceKind);

        var later = Now.AddYears(5);
        var hits = catalog.Retrieve(tenant, user, exactKey: null, later);
        hits.Select(hit => hit.Text).ShouldBe(["Shiraz", "chat line", "ticket line"], ignoreOrder: true);

        var policy = new AgentMemoryPolicyRecord(Guid.NewGuid(), tenant);
        policy.Set(exactFactsOnly: true, maxEpisodicDays: 30, maxSemanticDays: 10);
        policy.ExactFactsOnly.ShouldBeTrue();
        policy.MaxEpisodicDays.ShouldBeNull();
        policy.MaxSemanticDays.ShouldBeNull();

        var erased = catalog.Erase(tenant, user);
        erased.Removed.ShouldBe(5);
        erased.WorkingSessions.ShouldBe([(hooshvareId, sessionId)]);
        catalog.Retrieve(tenant, user, exactKey: null, later).ShouldBeEmpty();
        catalog.GetShared(tenant, runId, "draft").ShouldBeNull();
        catalog.Episodes(tenant, user).ShouldBeEmpty();
    }

    [Fact]
    public void Extraction_drops_other_tenants_and_does_not_read_fact_lines()
    {
        var tenant = Guid.NewGuid();
        var other = Guid.NewGuid();
        SemanticFactExtraction.Parse("fact: city = Shiraz\nfact: plan = gold").ShouldBeEmpty();

        var parsed = SemanticFactExtraction.Parse(
            "```json\n{\"facts\":["
            + "{\"key\":\"city\",\"value\":\"Shiraz\",\"confidence\":0.9},"
            + "{\"key\":\"plan\",\"value\":\"gold\",\"confidence\":1.4,\"tenantId\":\"" + other.ToString("D") + "\"},"
            + "{\"key\":\"lang\",\"value\":\"fa\",\"confidence\":0.4,\"tenantId\":\"" + tenant.ToString("D") + "\"}"
            + "]}\n```");

        SemanticFactExtraction.ForTenant(tenant, parsed).Select(fact => fact.Key).ShouldBe(["city", "lang"]);
        SemanticFactExtraction.ForTenant(tenant, parsed).Single(fact => fact.Key == "lang").Confidence.ShouldBe(0.4d);
        SemanticFactExtraction.ForTenant(other, parsed).Select(fact => fact.Key).ShouldBe(["city", "plan"]);
        SemanticFactExtraction.ForTenant(other, parsed).Single(fact => fact.Key == "plan").Confidence.ShouldBe(1d);
        SemanticFactExtraction.ScopeMatches(tenant, other).ShouldBeFalse();
        SemanticFactExtraction.ScopeMatches(tenant, tenant).ShouldBeTrue();
        SemanticFactExtraction.ScopeMatches(null, null).ShouldBeTrue();
    }

    [Fact]
    public void Shared_run_memory_is_scoped_to_the_run()
    {
        var catalog = new AgentMemoryCatalog();
        var tenant = Guid.NewGuid();
        var subject = AgentMemorySubject.User(Guid.NewGuid());
        var run = Guid.NewGuid();
        catalog.SetShared(tenant, run, subject, "slot", "one");
        catalog.SetShared(tenant, run, subject, "slot", "two");
        catalog.GetShared(tenant, run, "slot").ShouldBe("two");
        catalog.GetShared(tenant, Guid.NewGuid(), "slot").ShouldBeNull();
        catalog.GetShared(Guid.NewGuid(), run, "slot").ShouldBeNull();
    }
}
