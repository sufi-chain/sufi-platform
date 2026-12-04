using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Data;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Application.Tests.Data;

/// <summary>
/// Uses the real unit-of-work manager. <c>Begin(requiresNew: true)</c> while a unit of work
/// is current makes the repository observe a different unit of work, which is the nested
/// transaction that deadlocks the host seeder.
/// </summary>
public class InheritedWorkspaceCredentialBlankingDataSeedContributorTests
    : SufiAITestBase<SufiAIApplicationTestModule>
{
    private const string WorkspaceKey = "copied-workspace-key";
    private const string RouteKey = "copied-route-key";

    [Fact]
    public async Task Should_clear_credentials_inside_the_ambient_unit_of_work()
    {
        var tenantId = Guid.NewGuid();
        var withWorkspaceKey = InheritedWorkspace(tenantId, WorkspaceKey, null);
        var withRouteKey = InheritedWorkspace(tenantId, null, RouteKey);
        var alreadyBlank = InheritedWorkspace(tenantId, null, null);
        var harness = CreateHarness(withWorkspaceKey, withRouteKey, alreadyBlank);
        var unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
        unitOfWorkManager.Current.ShouldBeNull();

        using (var ambient = unitOfWorkManager.Begin(isTransactional: true))
        {
            await harness.Contributor.SeedAsync(new DataSeedContext(tenantId));

            harness.Snapshot.ShouldNotBeNull();
            harness.Snapshot.UnitOfWork.ShouldBeSameAs(ambient);
            harness.Snapshot.UnitOfWork!.Outer.ShouldBeNull();
            ambient.IsCompleted.ShouldBeFalse();
            await AssertClearedAsync(harness, tenantId);
            await ambient.CompleteAsync();
        }

        unitOfWorkManager.Current.ShouldBeNull();
    }

    [Fact]
    public async Task Should_begin_one_transaction_when_no_unit_of_work_is_current()
    {
        var tenantId = Guid.NewGuid();
        var withWorkspaceKey = InheritedWorkspace(tenantId, WorkspaceKey, null);
        var withRouteKey = InheritedWorkspace(tenantId, null, RouteKey);
        var alreadyBlank = InheritedWorkspace(tenantId, null, null);
        var harness = CreateHarness(withWorkspaceKey, withRouteKey, alreadyBlank);
        var unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
        unitOfWorkManager.Current.ShouldBeNull();

        await harness.Contributor.SeedAsync(new DataSeedContext(null));

        harness.Snapshot.ShouldNotBeNull();
        harness.Snapshot.UnitOfWork.ShouldNotBeNull();
        harness.Snapshot.UnitOfWork.Options.IsTransactional.ShouldBeTrue();
        harness.Snapshot.UnitOfWork.IsCompleted.ShouldBeTrue();
        unitOfWorkManager.Current.ShouldBeNull();
        await AssertClearedAsync(harness, null);
    }

    private static async Task AssertClearedAsync(Harness harness, Guid? tenantId)
    {
        harness.Snapshot!.SoftDeleteDisabled.ShouldBeTrue();
        harness.Snapshot.TenantId.ShouldBe(tenantId);
        harness.Snapshot.LiveViewSuppressed.ShouldBeTrue();
        harness.WithWorkspaceKey.ApiKey.ShouldBeNull();
        harness.WithRouteKey.ModelConfigurations.Single().ApiKey.ShouldBeNull();
        harness.AlreadyBlank.ApiKey.ShouldBeNull();
        harness.Logger.Messages.Count.ShouldBe(1);
        harness.Logger.Messages[0].ShouldContain("2");
        harness.Logger.Messages[0].ShouldNotContain(WorkspaceKey);
        harness.Logger.Messages[0].ShouldNotContain(RouteKey);
        await harness.Repository.Received(1).UpdateAsync(
            harness.WithWorkspaceKey,
            true,
            Arg.Any<CancellationToken>());
        await harness.Repository.Received(1).UpdateAsync(
            harness.WithRouteKey,
            true,
            Arg.Any<CancellationToken>());
        await harness.Repository.DidNotReceive().UpdateAsync(
            harness.AlreadyBlank,
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    private Harness CreateHarness(Workspace withWorkspaceKey, Workspace withRouteKey, Workspace alreadyBlank)
    {
        var repository = Substitute.For<IWorkspaceRepository>();
        var liveView = new TrackingLiveView();
        var logger = new CapturingLogger();
        var currentTenant = GetRequiredService<ICurrentTenant>();
        var dataFilter = GetRequiredService<IDataFilter>();
        var unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
        ListSnapshot? snapshot = null;
        repository.ListInheritedStoredAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                snapshot = new ListSnapshot(
                    unitOfWorkManager.Current,
                    !dataFilter.IsEnabled<ISoftDelete>(),
                    currentTenant.Id,
                    liveView.Depth > 0);
                return new List<Workspace> { withWorkspaceKey, withRouteKey, alreadyBlank };
            });
        repository.UpdateAsync(Arg.Any<Workspace>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Workspace>());

        var contributor = new InheritedWorkspaceCredentialBlankingDataSeedContributor(
            repository,
            liveView,
            currentTenant,
            dataFilter,
            unitOfWorkManager,
            logger);

        return new Harness(contributor, repository, logger, withWorkspaceKey, withRouteKey, alreadyBlank, () => snapshot);
    }

    private static Workspace InheritedWorkspace(Guid? tenantId, string? workspaceKey, string? routeKey)
    {
        var workspace = new Workspace(
            Guid.NewGuid(),
            "inherited-" + Guid.NewGuid().ToString("N")[..8],
            AIProviderType.OpenAI,
            "gpt-4",
            tenantId);
        workspace.MarkAsInherited(Guid.NewGuid(), Guid.NewGuid());
        if (workspaceKey != null)
        {
            workspace.UpdateConfiguration("gpt-4", workspaceKey, null);
        }

        workspace.AddModelConfiguration(
            AICapabilityType.ChatCompletion,
            "gpt-4",
            apiKey: routeKey);
        return workspace;
    }

    private sealed class Harness
    {
        private readonly Func<ListSnapshot?> _snapshot;

        public Harness(
            InheritedWorkspaceCredentialBlankingDataSeedContributor contributor,
            IWorkspaceRepository repository,
            CapturingLogger logger,
            Workspace withWorkspaceKey,
            Workspace withRouteKey,
            Workspace alreadyBlank,
            Func<ListSnapshot?> snapshot)
        {
            Contributor = contributor;
            Repository = repository;
            Logger = logger;
            WithWorkspaceKey = withWorkspaceKey;
            WithRouteKey = withRouteKey;
            AlreadyBlank = alreadyBlank;
            _snapshot = snapshot;
        }

        public InheritedWorkspaceCredentialBlankingDataSeedContributor Contributor { get; }

        public IWorkspaceRepository Repository { get; }

        public CapturingLogger Logger { get; }

        public Workspace WithWorkspaceKey { get; }

        public Workspace WithRouteKey { get; }

        public Workspace AlreadyBlank { get; }

        public ListSnapshot? Snapshot => _snapshot();
    }

    private sealed class ListSnapshot
    {
        public ListSnapshot(
            IUnitOfWork? unitOfWork,
            bool softDeleteDisabled,
            Guid? tenantId,
            bool liveViewSuppressed)
        {
            UnitOfWork = unitOfWork;
            SoftDeleteDisabled = softDeleteDisabled;
            TenantId = tenantId;
            LiveViewSuppressed = liveViewSuppressed;
        }

        public IUnitOfWork? UnitOfWork { get; }

        public bool SoftDeleteDisabled { get; }

        public Guid? TenantId { get; }

        public bool LiveViewSuppressed { get; }
    }

    private sealed class TrackingLiveView : IInheritedWorkspaceLiveView
    {
        public int Depth { get; private set; }

        public IDisposable Suppress()
        {
            Depth++;
            return new Scope(this);
        }

        public Task<Workspace> ApplyAsync(
            Workspace workspace,
            bool includeDetails,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(workspace);
        }

        public Task<List<Workspace>> ApplyAsync(
            IReadOnlyList<Workspace> workspaces,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(workspaces.ToList());
        }

        private sealed class Scope : IDisposable
        {
            private readonly TrackingLiveView _view;

            public Scope(TrackingLiveView view)
            {
                _view = view;
            }

            public void Dispose()
            {
                _view.Depth--;
            }
        }
    }

    private sealed class CapturingLogger : ILogger<InheritedWorkspaceCredentialBlankingDataSeedContributor>
    {
        public List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
