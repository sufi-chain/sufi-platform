using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Etos;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormRecordJobTenantTests
{
    private static readonly Guid DemoTenant = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid UserId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task ExportJob_EnqueuedInTenantDemo_ExecutedFromHostContext_RunsInTenantAndCompletes()
    {
        var job = new FormDataJob(Guid.NewGuid(), DemoTenant, FormDataJobType.Export, Guid.NewGuid(), "qa-form", UserId);
        var active = HostTenant();
        var jobs = Substitute.For<IFormDataJobRepository>();
        jobs.GetAsync(job.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            active.Id.ShouldBe(DemoTenant);
            return job;
        });
        jobs.UpdateAsync(Arg.Any<FormDataJob>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<FormDataJob>());

        var definitions = Substitute.For<IFormDefinitionRepository>();
        definitions.GetByKeyAsync("qa-form", true, Arg.Any<CancellationToken>()).Returns(Published("qa-form"));
        var records = Substitute.For<IFormRecordRepository>();
        records.GetCountByFormKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(0L);
        records.GetListByFormKeyAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(new List<FormRecord>());
        var files = Substitute.For<IFileItemAppService>();
        files.UploadForIntegrationAsync(Arg.Any<UploadFileInput>()).Returns(new FileItemDto { Id = Guid.NewGuid() });
        var events = Substitute.For<IDistributedEventBus>();
        events.PublishAsync(Arg.Any<FormDataJobCompletedEto>()).Returns(Task.CompletedTask);
        var settings = Substitute.For<Volo.Abp.Settings.ISettingProvider>();
        settings.GetOrNullAsync(Arg.Any<string>()).Returns((string?)null);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));

        var sut = new FormRecordExportJob(
            jobs,
            definitions,
            records,
            Substitute.For<IFormRecordIndexRepository>(),
            Substitute.For<ITagLinkAppService>(),
            Substitute.For<ITagRepository>(),
            files,
            settings,
            events,
            clock,
            active.Tenant,
            new FormRecordOrganizationUnitDisplay(
                Substitute.For<SufiChain.SufiPlatform.Identity.IOrganizationUnitRepository>(),
                Substitute.For<Microsoft.Extensions.Localization.IStringLocalizer<Localization.SufiFormsResource>>()),
            NullLogger<FormRecordExportJob>.Instance);

        await sut.ExecuteAsync(new FormRecordExportJobArgs { FormDataJobId = job.Id, TenantId = DemoTenant });

        job.Status.ShouldBe(FormDataJobStatus.Succeeded);
        job.ResultFileItemId.ShouldNotBeNull();
        await files.Received(1).UploadForIntegrationAsync(Arg.Is<UploadFileInput>(input =>
            input.FolderPath == "/SufiForms/exports/qa-form"));
    }

    [Fact]
    public async Task ImportJob_EnqueuedInTenantDemo_ExecutedFromHostContext_RunsInTenant()
    {
        var job = new FormDataJob(Guid.NewGuid(), DemoTenant, FormDataJobType.Import, Guid.NewGuid(), "qa-form", UserId);
        job.Cancel();
        var active = HostTenant();
        var jobs = Substitute.For<IFormDataJobRepository>();
        jobs.GetAsync(job.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            active.Id.ShouldBe(DemoTenant);
            return job;
        });

        var sut = new FormRecordImportJob(
            jobs,
            Substitute.For<IFormDefinitionRepository>(),
            Substitute.For<IFormRecordRepository>(),
            new FormRecordManager(),
            new FormRecordIndexService(Substitute.For<IFormRecordIndexRepository>(), SimpleGuidGenerator.Instance),
            Substitute.For<IFileItemAppService>(),
            Substitute.For<ITagRepository>(),
            new TagManager(Substitute.For<ITagRepository>()),
            Substitute.For<ITagLinkAppService>(),
            Substitute.For<Volo.Abp.Settings.ISettingProvider>(),
            Substitute.For<IDistributedEventBus>(),
            Substitute.For<IClock>(),
            active.Tenant,
            Substitute.For<IUnitOfWorkManager>(),
            NullLogger<FormRecordImportJob>.Instance);

        await sut.ExecuteAsync(new FormRecordImportJobArgs { FormDataJobId = job.Id, TenantId = DemoTenant });

        job.Status.ShouldBe(FormDataJobStatus.Cancelled);
    }

    [Fact]
    public async Task EnqueueExport_ArgsCarryTenantId()
    {
        var definition = Published("qa-form");
        var (service, background, jobs) = Service(definition);
        FormRecordExportJobArgs? captured = null;
        background.EnqueueAsync(Arg.Do<FormRecordExportJobArgs>(args => captured = args))
            .Returns("1");
        jobs.InsertAsync(Arg.Any<FormDataJob>(), true, Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<FormDataJob>());
        jobs.HasRunningJobAsync(definition.Id, FormDataJobType.Export, Arg.Any<CancellationToken>()).Returns(false);

        await service.EnqueueExportAsync("qa-form", new EnqueueExportJobDto());

        captured.ShouldNotBeNull();
        captured!.TenantId.ShouldBe(DemoTenant);
    }

    [Fact]
    public async Task EnqueueImport_ArgsCarryTenantId()
    {
        var definition = Published("qa-form");
        var (service, background, jobs) = Service(definition);
        FormRecordImportJobArgs? captured = null;
        background.EnqueueAsync(Arg.Do<FormRecordImportJobArgs>(args => captured = args))
            .Returns("1");
        jobs.InsertAsync(Arg.Any<FormDataJob>(), true, Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<FormDataJob>());
        jobs.HasRunningJobAsync(definition.Id, FormDataJobType.Import, Arg.Any<CancellationToken>()).Returns(false);

        await service.EnqueueImportAsync("qa-form", new EnqueueImportJobDto { SourceFileItemId = Guid.NewGuid() });

        captured.ShouldNotBeNull();
        captured!.TenantId.ShouldBe(DemoTenant);
    }

    [Fact]
    public async Task EnqueueImport_DraftDefinition_ThrowsFormDefinitionNotPublished()
    {
        var definition = new FormDefinition(Guid.NewGuid(), DemoTenant, "qa-form", "QA", "QA");
        var (service, background, jobs) = Service(definition);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            service.EnqueueImportAsync("qa-form", new EnqueueImportJobDto { SourceFileItemId = Guid.NewGuid() }));

        error.Code.ShouldBe(SufiFormsErrorCodes.FormDefinitionNotPublished);
        await jobs.DidNotReceive().InsertAsync(Arg.Any<FormDataJob>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await background.DidNotReceive().EnqueueAsync(Arg.Any<FormRecordImportJobArgs>());
    }

    private static (FormDataJobAppService Service, IBackgroundJobManager Background, IFormDataJobRepository Jobs) Service(
        FormDefinition definition)
    {
        var jobs = Substitute.For<IFormDataJobRepository>();
        var definitions = Substitute.For<IFormDefinitionRepository>();
        definitions.GetByKeyAsync(definition.Key, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(definition);
        var background = Substitute.For<IBackgroundJobManager>();
        var service = new FormDataJobAppService(
            jobs,
            definitions,
            background,
            Substitute.For<IFileItemAppService>());
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(DemoTenant);
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns(UserId);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<IGuidGenerator>().Returns(SimpleGuidGenerator.Instance);
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
        lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
        typeof(FormDataJobAppService).GetProperty("LazyServiceProvider", BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(service, lazy);
        return (service, background, jobs);
    }

    private static FormDefinition Published(string key)
    {
        var definition = new FormDefinition(Guid.NewGuid(), DemoTenant, key, key, key);
        definition.AddField(new FormField(Guid.NewGuid(), "fullName", FormFieldType.Text, "Name"));
        definition.Publish(incrementVersion: false);
        return definition;
    }

    private static ActiveTenant HostTenant()
    {
        Guid? id = null;
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(_ => id);
        tenant.Change(Arg.Any<Guid?>()).Returns(call =>
        {
            id = call.Arg<Guid?>();
            return Substitute.For<IDisposable>();
        });
        return new ActiveTenant(tenant);
    }

    private sealed class ActiveTenant(ICurrentTenant tenant)
    {
        public ICurrentTenant Tenant { get; } = tenant;

        public Guid? Id => Tenant.Id;
    }
}
