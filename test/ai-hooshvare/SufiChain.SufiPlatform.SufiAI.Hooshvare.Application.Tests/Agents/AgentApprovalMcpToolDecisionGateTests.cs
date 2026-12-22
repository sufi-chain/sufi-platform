using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentApprovalMcpToolDecisionGateTests
{
    [Fact]
    public async Task Tenant_tool_name_rule_blocks_read_tool_when_no_run_can_be_paused()
    {
        HooshvareToolSession.ClearToolTrace();
        var list = AgentToolApprovalList.WithHostMinimum();
        list.Add(new AgentToolApprovalRule(
            Guid.NewGuid(),
            tenantId: null,
            isHostMinimum: false,
            matchKind: AgentToolApprovalMatchKind.ToolName,
            effect: null,
            toolName: "identity.search_users",
            category: null));

        var gate = new AgentApprovalMcpToolDecisionGate(
            new FakeRules(list),
            new AgentTurnToolCallLog(),
            Substitute.For<IAgentPublishApprovalSink>(),
            null!);

        var reason = await gate.GetBlockReasonAsync(
            new WorkspaceContext { WorkspaceName = "ws", CallContext = AgentCallContext.Anonymous(null, null) },
            "identity.search_users",
            new Dictionary<string, object?>());

        reason.ShouldNotBeNull();
        reason.ShouldBe(AgentToolGovernanceMessages.PausedForApproval);
    }

    [Fact]
    public async Task No_matching_rule_allows_tool_when_no_scope_is_stored()
    {
        HooshvareToolSession.ClearToolTrace();
        var gate = new AgentApprovalMcpToolDecisionGate(
            new FakeRules(AgentToolApprovalList.WithHostMinimum()),
            new AgentTurnToolCallLog(),
            Substitute.For<IAgentPublishApprovalSink>(),
            null!);

        var reason = await gate.GetBlockReasonAsync(
            new WorkspaceContext { WorkspaceName = "ws", CallContext = AgentCallContext.Anonymous(null, null) },
            "identity.search_users",
            new Dictionary<string, object?>());

        reason.ShouldBeNull();
    }

    [Fact]
    public async Task Tenant_tool_name_rule_pauses_read_tool_when_run_context_is_present()
    {
        HooshvareToolSession.ClearToolTrace();
        var list = AgentToolApprovalList.WithHostMinimum();
        list.Add(new AgentToolApprovalRule(
            Guid.NewGuid(),
            tenantId: null,
            isHostMinimum: false,
            matchKind: AgentToolApprovalMatchKind.ToolName,
            effect: null,
            toolName: "identity.search_users",
            category: null));
        var runId = Guid.NewGuid();
        var runs = Substitute.For<LiveAgentRunCoordinator>(
            Substitute.For<Volo.Abp.Domain.Repositories.IRepository<AgentRun, Guid>>(),
            Substitute.For<SufiChain.SufiPlatform.Features.IFeatureChecker>(),
            null!,
            null!,
            Substitute.For<Volo.Abp.BackgroundJobs.IBackgroundJobManager>(),
            Substitute.For<Volo.Abp.MultiTenancy.ICurrentTenant>(),
            Substitute.For<Volo.Abp.Users.ICurrentUser>(),
            Substitute.For<Volo.Abp.Guids.IGuidGenerator>(),
            Substitute.For<Volo.Abp.Timing.IClock>(),
            Substitute.For<IChatAgentTurnEntitlement>());
        runs.TrySuspendAsync(
                runId,
                "identity.search_users",
                "ws",
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<IReadOnlyDictionary<string, object?>>(),
                Arg.Any<CancellationToken>())
            .Returns(true);
        var gate = new AgentApprovalMcpToolDecisionGate(
            new FakeRules(list),
            new AgentTurnToolCallLog(),
            Substitute.For<IAgentPublishApprovalSink>(),
            runs);

        var reason = await gate.GetBlockReasonAsync(
            new WorkspaceContext
            {
                WorkspaceName = "ws",
                CallContext = AgentCallContext.Anonymous(null, null),
                Metadata = new Dictionary<string, object?>
                {
                    [LiveAgentRunResume.RunIdMetadataKey] = runId.ToString("D")
                }
            },
            "identity.search_users",
            new Dictionary<string, object?>());

        reason.ShouldBe(AgentToolGovernanceMessages.PausedForApproval + " runId=" + runId.ToString("D"));
    }

    [Fact]
    public async Task Host_minimum_rule_cannot_be_bypassed_by_tenant_rule_removal()
    {
        HooshvareToolSession.ClearToolTrace();
        var list = AgentToolApprovalList.WithHostMinimum();
        var hostRule = list.Rules.First(rule => rule.IsHostMinimum);
        Should.Throw<Volo.Abp.BusinessException>(() => list.Remove(hostRule.Id));
        list.Rules.ShouldContain(rule => rule.Id == hostRule.Id);

        var gate = new AgentApprovalMcpToolDecisionGate(
            new FakeRules(list),
            new AgentTurnToolCallLog(),
            Substitute.For<IAgentPublishApprovalSink>(),
            null!);
        var category = hostRule.Category!;
        var toolName = category switch
        {
            AgentToolApprovalCategories.Publish => "cms.publish_page",
            AgentToolApprovalCategories.Send => "mail.send",
            AgentToolApprovalCategories.Payment => "payment.charge",
            _ => "cms.publish_page"
        };
        var reason = await gate.GetBlockReasonAsync(
            new WorkspaceContext { WorkspaceName = "ws", CallContext = AgentCallContext.Anonymous(null, null) },
            toolName,
            new Dictionary<string, object?>());

        reason.ShouldNotBeNull();
    }

    private sealed class FakeRules : AgentApprovalRuleProvider
    {
        private readonly AgentToolApprovalList _list;
        public FakeRules(AgentToolApprovalList list) : base(null!, null!, null!) { _list = list; }
        public override Task<AgentToolApprovalList> GetEffectiveListAsync() => Task.FromResult(_list);
        public override Task<int?> GetMaxDistinctToolCallsAsync() => Task.FromResult<int?>(null);
    }
}
