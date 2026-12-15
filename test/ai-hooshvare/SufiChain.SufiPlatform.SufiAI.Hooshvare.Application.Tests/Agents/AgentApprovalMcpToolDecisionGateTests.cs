using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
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

    private sealed class FakeRules : AgentApprovalRuleProvider
    {
        private readonly AgentToolApprovalList _list;
        public FakeRules(AgentToolApprovalList list) : base(null!, null!, null!) { _list = list; }
        public override Task<AgentToolApprovalList> GetEffectiveListAsync() => Task.FromResult(_list);
        public override Task<int?> GetMaxDistinctToolCallsAsync() => Task.FromResult<int?>(null);
    }
}
