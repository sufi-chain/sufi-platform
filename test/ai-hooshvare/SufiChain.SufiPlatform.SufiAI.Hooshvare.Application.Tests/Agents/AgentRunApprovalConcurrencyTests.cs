using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentRunApprovalConcurrencyTests
{
    [Fact]
    public async Task Two_concurrent_decisions_execute_the_tool_once()
    {
        var guids = new TestGuidGenerator();
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(DateTime.UtcNow);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var run = LiveAgentRunResume.Open(
            guids.Create(),
            null,
            Guid.NewGuid(),
            "hello",
            ProductAgentKeys.Chat,
            guids,
            "live-1");
        var payload = LiveAgentRunResume.BuildPayload(
            "identity.search_users",
            "ws",
            "Full",
            Guid.NewGuid().ToString("D"),
            "{}")!;
        LiveAgentRunResume.TrySuspend(run, "identity.search_users", payload, clock.Now, guids)
            .ShouldBeTrue();

        var runs = Substitute.For<IRepository<AgentRun, Guid>>();
        runs.FindAsync(run.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(run);
        var tool = Substitute.For<IMCPTool>();
        tool.Name.Returns("identity.search_users");
        var registry = Substitute.For<IMCPToolRegistry>();
        registry.ResolveAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new MCPToolResolutionResult { Tools = new List<IMCPTool> { tool } });
        var executor = Substitute.For<IMCPToolExecutor>();
        executor.ExecuteAsync(tool, Arg.Any<WorkspaceContext>(), Arg.Any<Dictionary<string, object?>>(), Arg.Any<CancellationToken>())
            .Returns(MCPToolExecutionResult.CreateSuccess("ok", 1));

        var service = new AgentRunApprovalAppService(
            runs,
            registry,
            executor,
            Substitute.For<AgentMemoryWriter>(
                Substitute.For<IRepository<AgentSemanticFactRecord, Guid>>(),
                Substitute.For<IRepository<AgentEpisodicMemoryRecord, Guid>>(),
                Substitute.For<IRepository<AgentRunSharedMemoryRecord, Guid>>(),
                tenant,
                guids,
                clock),
            Substitute.For<IChatAgentTurnEntitlement>());
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenant>(tenant);
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<IGuidGenerator>(guids);
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        var input = new DecideAgentRunInput { RunId = run.Id, Approved = true };
        var first = service.DecideAsync(input);
        var second = service.DecideAsync(input);
        try
        {
            await Task.WhenAll(first, second);
        }
        catch (BusinessException)
        {
        }

        await executor.Received(1).ExecuteAsync(
            tool,
            Arg.Any<WorkspaceContext>(),
            Arg.Any<Dictionary<string, object?>>(),
            Arg.Any<CancellationToken>());
    }

    private sealed class TestGuidGenerator : IGuidGenerator
    {
        public Guid Create() => Guid.NewGuid();
    }
}
