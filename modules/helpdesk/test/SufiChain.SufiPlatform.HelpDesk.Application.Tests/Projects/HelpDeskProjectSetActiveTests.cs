using Microsoft.Extensions.DependencyInjection;
using MsOptions = Microsoft.Extensions.Options.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Localization;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskProjectSetActiveTests
{
    [Fact]
    public async Task SetActiveAsync_KeepsOtherSettings_WhenOnlyActiveChanges()
    {
        var id = Guid.NewGuid();
        var project = new HelpDeskProject(id, "Desk", "desk");
        project.SetDescription("notes");
        project.SetStorageType(StorageType.LocalOnly);
        project.Deactivate();

        var repository = Substitute.For<IHelpDeskProjectRepository>();
        repository.GetAsync(id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(project);
        repository.UpdateAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<HelpDeskProject>());

        var bus = Substitute.For<IDistributedEventBus>();
        bus.PublishAsync(Arg.Any<HelpDeskProjectUpdatedEto>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);

        var storage = Substitute.For<IKBStoragePolicyChecker>();
        var service = new HelpDeskProjectAppService(
            repository,
            Substitute.For<IProjectAiWorkspaceAssignmentRepository>(),
            Substitute.For<IHelpDeskProjectAiWorkspaceAssignmentInitializer>(),
            bus,
            Array.Empty<IHelpDeskProjectLanguageRemovalValidator>(),
            MsOptions.Create(new AbpLocalizationOptions()),
            storage,
            Substitute.For<IHelpDeskProjectAccessGrantRepository>());

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));
        var services = new ServiceCollection();
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        var result = await service.SetActiveAsync(id, true);

        result.IsActive.ShouldBeTrue();
        project.IsActive.ShouldBeTrue();
        project.Name.ShouldBe("Desk");
        project.Slug.ShouldBe("desk");
        project.Description.ShouldBe("notes");
        project.StorageType.ShouldBe(StorageType.LocalOnly);
        await storage.DidNotReceive().EnsureAllowedAsync(Arg.Any<StorageType>(), Arg.Any<CancellationToken>());
        await repository.Received(1).UpdateAsync(project, true, Arg.Any<CancellationToken>());
    }
}
