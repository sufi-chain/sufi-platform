using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace SufiChain.SufiPlatform.SufiWorks;

/// <summary>
/// HDP-12. A typed slug that is already used is rejected. A slug derived from the name still gets a suffix.
/// </summary>
public class HelpDeskProjectSlugTests
{
    [Fact]
    public async Task CreateAsync_ExplicitSlugTaken_ThrowsSlugExists()
    {
        var existing = new HelpDeskProject(Guid.NewGuid(), "Other", "qa-hdp-12");
        var repository = Repository();
        repository.FindBySlugAsync("qa-hdp-12", Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(existing);
        var service = Service(repository);

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(new CreateHelpDeskProjectDto
        {
            Name = "QA",
            Key = "QA",
            Slug = "qa-hdp-12"
        }));

        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectSlugAlreadyExists);
        await repository.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
    }

    [Fact]
    public async Task CreateAsync_NameDerivedSlug_StillSuffixes()
    {
        var existing = new HelpDeskProject(Guid.NewGuid(), "Other", "desk");
        var repository = Repository();
        repository.FindBySlugAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<string>() == "desk" ? existing : null);
        HelpDeskProject? inserted = null;
        repository.InsertAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                inserted = call.Arg<HelpDeskProject>();
                return inserted;
            });
        var service = Service(repository);

        var created = await service.CreateAsync(new CreateHelpDeskProjectDto { Name = "Desk", Key = "DESK" });

        created.Slug.ShouldBe("desk-2");
        inserted.ShouldNotBeNull();
        inserted!.Slug.ShouldBe("desk-2");
    }

    private static IHelpDeskProjectRepository Repository()
    {
        var repository = Substitute.For<IHelpDeskProjectRepository>();
        repository.InsertAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<HelpDeskProject>());
        return repository;
    }

    [Fact]
    public async Task CreateAsync_SeedsTicketingBaselineBeforeReturning()
    {
        var repository = Repository();
        HelpDeskProject? inserted = null;
        repository.InsertAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => inserted = call.Arg<HelpDeskProject>());
        repository.FindBySlugAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((HelpDeskProject?)null);
        var baseline = Substitute.For<IHelpDeskProjectCreatedBaseline>();
        var service = Service(repository, baseline);

        var created = await service.CreateAsync(new CreateHelpDeskProjectDto { Name = "Desk", Key = "DESK" });

        inserted.ShouldNotBeNull();
        created.Id.ShouldBe(inserted!.Id);
        await baseline.Received(1).EnsureAsync(inserted.Id, "Desk", null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_InvalidKey_Throws()
    {
        var service = Service(Repository());

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(new CreateHelpDeskProjectDto
        {
            Name = "Desk",
            Key = "C1"
        }));

        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectKeyInvalid);
    }

    [Fact]
    public async Task CreateAsync_ReservedHdKey_Throws()
    {
        var service = Service(Repository());

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(new CreateHelpDeskProjectDto
        {
            Name = "Desk",
            Key = "hd"
        }));

        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectKeyReserved);
    }

    [Fact]
    public async Task CreateAsync_DuplicateKey_Throws()
    {
        var existing = new HelpDeskProject(Guid.NewGuid(), "Other", "other");
        existing.SetKey("CRM");
        var repository = Repository();
        repository.FindByKeyAsync("CRM", Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(existing);
        var service = Service(repository);

        var error = await Should.ThrowAsync<BusinessException>(() => service.CreateAsync(new CreateHelpDeskProjectDto
        {
            Name = "Desk",
            Key = "crm"
        }));

        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectKeyAlreadyExists);
    }

    [Fact]
    public async Task CreateAsync_ValidKey_StoresUppercaseAndEnsuresFolders()
    {
        var repository = Repository();
        repository.FindBySlugAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((HelpDeskProject?)null);
        HelpDeskProject? inserted = null;
        repository.InsertAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => inserted = call.Arg<HelpDeskProject>());
        var folders = Substitute.For<IHelpDeskProjectFolderProvisioner>();
        folders.EnsureAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var service = Service(repository, folders: folders);

        var created = await service.CreateAsync(new CreateHelpDeskProjectDto { Name = "Crm", Key = "crm" });

        created.Key.ShouldBe("CRM");
        inserted!.Key.ShouldBe("CRM");
        await folders.Received(1).EnsureAsync("CRM", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_SetsKeyOnce_ThenRejectsADifferentKey()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Desk", "desk");
        var repository = Repository();
        repository.GetAsync(project.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(project);
        repository.UpdateAsync(Arg.Any<HelpDeskProject>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<HelpDeskProject>());
        var folders = Substitute.For<IHelpDeskProjectFolderProvisioner>();
        folders.EnsureAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var service = Service(repository, folders: folders);

        var updated = await service.UpdateAsync(project.Id, new UpdateHelpDeskProjectDto
        {
            Name = "Desk",
            Key = "sup",
            IsActive = true
        });

        updated.Key.ShouldBe("SUP");
        await folders.Received(1).EnsureAsync("SUP", Arg.Any<CancellationToken>());

        var error = await Should.ThrowAsync<BusinessException>(() => service.UpdateAsync(project.Id, new UpdateHelpDeskProjectDto
        {
            Name = "Desk",
            Key = "other",
            IsActive = true
        }));

        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectKeyImmutable);
        project.Key.ShouldBe("SUP");
    }

    private static HelpDeskProjectAppService Service(
        IHelpDeskProjectRepository repository,
        IHelpDeskProjectCreatedBaseline? baseline = null,
        IHelpDeskProjectFolderProvisioner? folders = null)
    {
        var bus = Substitute.For<IDistributedEventBus>();
        bus.PublishAsync(Arg.Any<HelpDeskProjectCreatedEto>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);
        bus.PublishAsync(Arg.Any<HelpDeskProjectUpdatedEto>(), Arg.Any<bool>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);
        var initializer = Substitute.For<IHelpDeskProjectAiWorkspaceAssignmentInitializer>();
        initializer.EnsureDefaultAssignmentsAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var storage = Substitute.For<IKBStoragePolicyChecker>();
        storage.EnsureAllowedAsync(Arg.Any<StorageType>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var service = new HelpDeskProjectAppService(
            repository,
            Substitute.For<IProjectAiWorkspaceAssignmentRepository>(),
            initializer,
            bus,
            Array.Empty<IHelpDeskProjectLanguageRemovalValidator>(),
            MsOptions.Create(new AbpLocalizationOptions()),
            storage,
            Substitute.For<IHelpDeskProjectAccessGrantRepository>());

        var features = Substitute.For<IFeatureChecker>();
        features.GetOrNullAsync(Arg.Any<string>()).Returns((string?)null);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));
        var services = new ServiceCollection();
        services.AddSingleton(features);
        services.AddSingleton(tenant);
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        if (baseline != null)
        {
            services.AddSingleton(baseline);
        }

        if (folders != null)
        {
            services.AddSingleton(folders);
        }

        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return service;
    }
}
