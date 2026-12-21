using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Etos;
using SufiChain.SufiPlatform.SufiForms.FileStructure;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using SufiChain.SufiPlatform.SufiForms.Settings;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiForms.Jobs;

public class FormRecordExportJobArgs : IMultiTenant
{
    public Guid FormDataJobId { get; set; }

    public Guid? TenantId { get; set; }
}

/// <summary>
/// An empty filter snapshot means every record. A snapshot with filters is the only narrowed export.
/// </summary>
public static class FormRecordExportScope
{
    private static readonly JsonSerializerOptions CaseInsensitiveJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static bool HasFilters(string? snapshot)
    {
        if (string.IsNullOrWhiteSpace(snapshot))
        {
            return false;
        }

        var filter = JsonSerializer.Deserialize<FormQueryInput>(snapshot, CaseInsensitiveJson);
        return filter?.Filters is { Count: > 0 };
    }
}

public class FormRecordExportJob : AsyncBackgroundJob<FormRecordExportJobArgs>, ITransientDependency
{
    protected IFormDataJobRepository JobRepository { get; }
    protected IFormDefinitionRepository DefinitionRepository { get; }
    protected IFormRecordRepository RecordRepository { get; }
    protected IFormRecordIndexRepository IndexRepository { get; }
    protected ITagLinkAppService TagLinkAppService { get; }
    protected ITagRepository TagRepository { get; }
    protected IFileItemAppService FileItemAppService { get; }
    protected ISettingProvider SettingProvider { get; }
    protected IDistributedEventBus EventBus { get; }
    protected IClock Clock { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected FormRecordOrganizationUnitDisplay OrganizationUnitDisplay { get; }
    new ILogger<FormRecordExportJob> Logger { get; }

    public FormRecordExportJob(
        IFormDataJobRepository jobRepository,
        IFormDefinitionRepository definitionRepository,
        IFormRecordRepository recordRepository,
        IFormRecordIndexRepository indexRepository,
        ITagLinkAppService tagLinkAppService,
        ITagRepository tagRepository,
        IFileItemAppService fileItemAppService,
        ISettingProvider settingProvider,
        IDistributedEventBus eventBus,
        IClock clock,
        ICurrentTenant currentTenant,
        FormRecordOrganizationUnitDisplay organizationUnitDisplay,
        ILogger<FormRecordExportJob> logger)
    {
        JobRepository = jobRepository;
        DefinitionRepository = definitionRepository;
        RecordRepository = recordRepository;
        IndexRepository = indexRepository;
        TagLinkAppService = tagLinkAppService;
        TagRepository = tagRepository;
        FileItemAppService = fileItemAppService;
        SettingProvider = settingProvider;
        EventBus = eventBus;
        Clock = clock;
        CurrentTenant = currentTenant;
        OrganizationUnitDisplay = organizationUnitDisplay;
        Logger = logger;
    }

    public override async Task ExecuteAsync(FormRecordExportJobArgs args)
    {
        using (CurrentTenant.Change(args.TenantId))
        {
            await ExecuteInTenantAsync(args);
        }
    }

    private async Task ExecuteInTenantAsync(FormRecordExportJobArgs args)
    {
        var job = await JobRepository.GetAsync(args.FormDataJobId);
        if (job.Status == FormDataJobStatus.Cancelled)
        {
            return;
        }

        job.Start(Clock.Now);
        await JobRepository.UpdateAsync(job, autoSave: true);

        var records = new List<FormRecord>();
        try
        {
            var definition = await DefinitionRepository.GetByKeyAsync(job.FormKey, includeDetails: true);
            var maxRows = await SettingProvider.GetAsync(SufiFormsSettings.MaxExportRows, SufiFormsConsts.DefaultMaxExportRows);
            if (FormRecordExportScope.HasFilters(job.FilterSnapshot))
            {
                var filter = JsonSerializer.Deserialize<FormQueryInput>(job.FilterSnapshot, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new FormQueryInput();
                var matchedIds = await ResolveFilterIdsAsync(definition, job.FormKey, filter);
                if (matchedIds.Count > maxRows)
                {
                    throw new BusinessException(SufiFormsErrorCodes.ExportRowLimitExceeded)
                        .WithData("maxRows", maxRows)
                        .WithData("total", matchedIds.Count);
                }

                records = [];
                foreach (var id in matchedIds.Take(maxRows))
                {
                    records.Add(await RecordRepository.GetAsync(id));
                }
            }
            else
            {
                var total = await RecordRepository.GetCountByFormKeyAsync(job.FormKey);
                if (total > maxRows)
                {
                    throw new BusinessException(SufiFormsErrorCodes.ExportRowLimitExceeded)
                        .WithData("maxRows", maxRows)
                        .WithData("total", total);
                }

                records = await RecordRepository.GetListByFormKeyAsync(job.FormKey, skipCount: 0, maxResultCount: maxRows);
            }

            var tagsByRecordId = new Dictionary<Guid, string>();
            foreach (var record in records)
            {
                var tags = await TagLinkAppService.GetTagsByEntityAsync(new EntityTagQueryInput
                {
                    EntityId = record.Id,
                    EntityType = SufiFormsConsts.TagLinkEntityType
                });
                tagsByRecordId[record.Id] = string.Join(';', tags.Select(tag => tag.Name));
            }

            var organizationUnitNames = await OrganizationUnitDisplay.ResolveJsonAsync(
                definition,
                records.Select(record => record.ValuesJson));
            var csv = FormRecordCsvHelper.BuildCsv(
                definition,
                records,
                tagsByRecordId: tagsByRecordId,
                organizationUnitNames: organizationUnitNames);
            var bytes = Encoding.UTF8.GetBytes(csv);

            var uploaded = await FileItemAppService.UploadForIntegrationAsync(new UploadFileInput
            {
                FileName = $"{job.FormKey}-export-{Clock.Now:yyyyMMddHHmmss}.csv",
                Content = bytes,
                MimeType = "text/csv",
                StructureKey = SufiFormsFileStructureKeys.ImportExport,
                FolderPath = SufiFormsFileStructurePaths.Export(job.FormKey),
                EntityType = SufiFormsConsts.TagLinkEntityType,
                EntityId = job.Id,
                AutoConfirm = true
            });

            job.Complete(Clock.Now, records.Count, records.Count, 0, uploaded.Id);
            await JobRepository.UpdateAsync(job, autoSave: true);
            await PublishCompletedEto(job);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Export job {JobId} failed.", job.Id);
            var loaded = records.Count;
            job.Fail(Clock.Now, ex.Message, loaded, 0, loaded, null);
            await JobRepository.UpdateAsync(job, autoSave: true);
            await PublishCompletedEto(job);
            throw;
        }
    }

    private async Task<List<Guid>> ResolveFilterIdsAsync(
        FormDefinition definition,
        string formKey,
        FormQueryInput input)
    {
        HashSet<Guid>? matchedIds = null;

        foreach (var filter in input.Filters)
        {
            List<Guid> ids;
            if (string.Equals(filter.Field, "tagId", StringComparison.OrdinalIgnoreCase) &&
                Guid.TryParse(filter.Value, out var tagId))
            {
                var links = await TagLinkAppService.GetLinksByTagAsync(tagId);
                ids = links
                    .Where(l => string.Equals(l.EntityType, SufiFormsConsts.TagLinkEntityType, StringComparison.Ordinal))
                    .Select(l => l.EntityId)
                    .Distinct()
                    .ToList();
            }
            else if (string.Equals(filter.Field, "tagName", StringComparison.OrdinalIgnoreCase))
            {
                var scope = string.IsNullOrWhiteSpace(definition.TagScope)
                    ? SufiFormsConsts.DefaultTagScope
                    : definition.TagScope;
                var tag = await TagRepository.FindByNameAsync(
                    scope,
                    (filter.Value ?? string.Empty).Trim().ToUpperInvariant(),
                    definition.TenantId);
                if (tag == null)
                {
                    ids = [];
                }
                else
                {
                    var links = await TagLinkAppService.GetLinksByTagAsync(tag.Id);
                    ids = links
                        .Where(l => string.Equals(l.EntityType, SufiFormsConsts.TagLinkEntityType, StringComparison.Ordinal))
                        .Select(l => l.EntityId)
                        .Distinct()
                        .ToList();
                }
            }
            else
            {
                ids = await IndexRepository.FindRecordIdsByFilterAsync(
                    formKey, filter.Field, filter.Op, filter.Value);
            }

            matchedIds = matchedIds == null
                ? ids.ToHashSet()
                : matchedIds.Intersect(ids).ToHashSet();
        }

        return matchedIds?.ToList() ?? [];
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
