using System.Text;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Etos;
using SufiChain.SufiPlatform.SufiForms.FileStructure;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.Tags.Tags;
using SufiChain.SufiPlatform.SufiForms.Settings;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiForms.Jobs;

public class FormRecordImportJobArgs : IMultiTenant
{
    public Guid FormDataJobId { get; set; }

    public Guid? TenantId { get; set; }
}

public class FormRecordImportJob : AsyncBackgroundJob<FormRecordImportJobArgs>, ITransientDependency
{
    protected IFormDataJobRepository JobRepository { get; }
    protected IFormDefinitionRepository DefinitionRepository { get; }
    protected IFormRecordRepository RecordRepository { get; }
    protected FormRecordManager RecordManager { get; }
    protected FormRecordIndexService IndexService { get; }
    protected IFileItemAppService FileItemAppService { get; }
    protected ITagRepository TagRepository { get; }
    protected TagManager TagManager { get; }
    protected ITagLinkAppService TagLinkAppService { get; }
    protected ISettingProvider SettingProvider { get; }
    protected IDistributedEventBus EventBus { get; }
    protected IClock Clock { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }
    new ILogger<FormRecordImportJob> Logger { get; }

    public FormRecordImportJob(
        IFormDataJobRepository jobRepository,
        IFormDefinitionRepository definitionRepository,
        IFormRecordRepository recordRepository,
        FormRecordManager recordManager,
        FormRecordIndexService indexService,
        IFileItemAppService fileItemAppService,
        ITagRepository tagRepository,
        TagManager tagManager,
        ITagLinkAppService tagLinkAppService,
        ISettingProvider settingProvider,
        IDistributedEventBus eventBus,
        IClock clock,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<FormRecordImportJob> logger)
    {
        JobRepository = jobRepository;
        DefinitionRepository = definitionRepository;
        RecordRepository = recordRepository;
        RecordManager = recordManager;
        IndexService = indexService;
        FileItemAppService = fileItemAppService;
        TagRepository = tagRepository;
        TagManager = tagManager;
        TagLinkAppService = tagLinkAppService;
        SettingProvider = settingProvider;
        EventBus = eventBus;
        Clock = clock;
        CurrentTenant = currentTenant;
        UnitOfWorkManager = unitOfWorkManager;
        Logger = logger;
    }

    public override async Task ExecuteAsync(FormRecordImportJobArgs args)
    {
        using (CurrentTenant.Change(args.TenantId))
        {
            await ExecuteInTenantAsync(args);
        }
    }

    private async Task ExecuteInTenantAsync(FormRecordImportJobArgs args)
    {
        var job = await JobRepository.GetAsync(args.FormDataJobId);
        if (job.Status == FormDataJobStatus.Cancelled)
        {
            return;
        }

        job.Start(Clock.Now);
        await JobRepository.UpdateAsync(job, autoSave: true);

        var processed = 0;
        var success = 0;
        var failure = 0;
        var errors = new StringBuilder();

        try
        {
            if (!job.SourceFileItemId.HasValue)
            {
                throw new BusinessException(SufiFormsErrorCodes.ImportFileNotFound);
            }

            var content = await FileItemAppService.GetDownloadContentAsync(job.SourceFileItemId.Value, token: null);
            if (content.IsForbidden || content.Content == null || content.Content.Content.Length == 0)
            {
                throw new BusinessException(SufiFormsErrorCodes.ImportFileNotFound);
            }

            var maxBytes = await SettingProvider.GetAsync(
                SufiFormsSettings.MaxImportFileSizeBytes,
                SufiFormsConsts.DefaultMaxImportFileSizeBytes);
            if (content.Content.Content.LongLength > maxBytes)
            {
                throw new BusinessException(SufiFormsErrorCodes.ImportFileSizeExceeded)
                    .WithData("maxBytes", maxBytes)
                    .WithData("actualBytes", content.Content.Content.LongLength);
            }

            var csv = Encoding.UTF8.GetString(content.Content.Content);
            var definition = await DefinitionRepository.GetByKeyAsync(job.FormKey, includeDetails: true);
            var rows = FormRecordCsvHelper.ParseCsv(definition, csv);
            var tagRows = FormRecordCsvHelper.ParseTagColumn(csv);

            foreach (var values in rows)
            {
                processed++;
                var tags = processed - 1 < tagRows.Count ? tagRows[processed - 1] : [];
                try
                {
                    using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                    var record = await RecordManager.CreateAsync(definition, values, job.TenantId);
                    await RecordRepository.InsertAsync(record, autoSave: true);
                    await IndexService.UpsertAsync(record, definition, values);
                    await SyncImportedTagsAsync(definition, record.Id, tags);
                    await uow.CompleteAsync();
                    success++;
                }
                catch (Exception rowEx)
                {
                    failure++;
                    errors.AppendLine($"Row {processed}: {rowEx.Message}");
                }
            }

            Guid? resultFileId = null;
            if (errors.Length > 0)
            {
                resultFileId = await UploadErrorReportAsync(job, errors.ToString());
            }

            if (success == 0 && failure > 0)
            {
                job.Fail(Clock.Now, errors.ToString(), processed, success, failure, resultFileId);
            }
            else
            {
                job.Complete(Clock.Now, processed, success, failure, resultFileId);
                if (errors.Length > 0)
                {
                    job.SetErrorSummary(errors.ToString());
                }
            }

            await JobRepository.UpdateAsync(job, autoSave: true);
            await PublishCompletedEto(job);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Import job {JobId} failed.", job.Id);
            job.Fail(Clock.Now, ex.Message, processed, success, failure, null);
            await JobRepository.UpdateAsync(job, autoSave: true);
            await PublishCompletedEto(job);
            throw;
        }
    }

    private async Task SyncImportedTagsAsync(FormDefinition definition, Guid recordId, IReadOnlyList<string> tagNames)
    {
        if (tagNames.Count == 0)
        {
            return;
        }

        var scope = string.IsNullOrWhiteSpace(definition.TagScope)
            ? SufiFormsConsts.DefaultTagScope
            : definition.TagScope;

        foreach (var name in tagNames)
        {
            var normalized = name.Trim().ToUpperInvariant();
            var tag = await TagRepository.FindByNameAsync(scope, normalized, definition.TenantId);
            if (tag == null)
            {
                tag = await TagManager.CreateAsync(name.Trim(), scope, tenantId: definition.TenantId);
                await TagRepository.InsertAsync(tag, autoSave: true);
            }

            await TagLinkAppService.AssignAsync(new AssignTagDto
            {
                TagId = tag.Id,
                EntityId = recordId,
                EntityType = SufiFormsConsts.TagLinkEntityType
            });
        }
    }

    private async Task<Guid> UploadErrorReportAsync(FormDataJob job, string report)
    {
        var uploaded = await FileItemAppService.UploadForIntegrationAsync(new UploadFileInput
        {
            FileName = $"{job.FormKey}-import-errors-{Clock.Now:yyyyMMddHHmmss}.txt",
            Content = Encoding.UTF8.GetBytes(report),
            MimeType = "text/plain",
            StructureKey = SufiFormsFileStructureKeys.ImportExport,
            FolderPath = SufiFormsFileStructurePaths.Import(job.FormKey),
            EntityType = SufiFormsConsts.TagLinkEntityType,
            EntityId = job.Id,
            AutoConfirm = true
        });
        return uploaded.Id;
    }

    private async Task PublishCompletedEto(FormDataJob job)
    {
        await EventBus.PublishAsync(new FormDataJobCompletedEto
        {
            FormDataJobId = job.Id,
            FormDefinitionId = job.FormDefinitionId,
            FormKey = job.FormKey,
            JobType = job.JobType,
            Status = job.Status,
            TenantId = job.TenantId,
            RequestedByUserId = job.RequestedByUserId,
            ProcessedCount = job.ProcessedCount,
            SuccessCount = job.SuccessCount,
            FailureCount = job.FailureCount,
            ResultFileItemId = job.ResultFileItemId,
            OccurredAt = Clock.Now
        });
    }
}
